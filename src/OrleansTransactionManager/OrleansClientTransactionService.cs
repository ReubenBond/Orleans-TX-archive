using Microsoft.Extensions.DependencyInjection;
using Orleans.Runtime;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Orleans.Transactions
{
    /// <summary>
    /// Orleans Client based implementation of <see cref="ITransactionService"/>.
    /// </summary>
    public class OrleansClientTransactionService : ITransactionService, IDisposable
    {
        private readonly TimeSpan proxyPublishInterval = TimeSpan.FromSeconds(5);

        private readonly ITransactionManager transactionManager;
        private readonly IClusterClient orleansClient;
        private readonly IInternalGrainFactory internalgrainFactory;
        private readonly TransactionManagerProxy[] proxy;
        private readonly ITransactionManagerProxy[] proxyRef;

        private readonly Timer proxyPublisher;

        private bool isRunning;

        /// <summary>
        /// Default constructor.
        /// </summary>
        /// <param name="transactionManager"><see cref="ITransactionManager"/> instance.</param>
        /// <param name="orleansClient"><see cref="IClusterClient"/> instance.</param>
        /// <param name="configuration"><see cref="TransactionConfiguration"/> instance.</param>
        public OrleansClientTransactionService(ITransactionManager transactionManager, IClusterClient orleansClient, TransactionsConfiguration configuration)
        {
            this.transactionManager = transactionManager;
            this.orleansClient = orleansClient;
            this.internalgrainFactory = orleansClient.ServiceProvider.GetRequiredService<IInternalGrainFactory>();

            proxy = new TransactionManagerProxy[configuration.TransactionManagerProxyCount];
            proxyRef = new ITransactionManagerProxy[configuration.TransactionManagerProxyCount];

            for (int i = 0; i < proxy.Length; i++)
            {
                proxy[i] = new TransactionManagerProxy(this.transactionManager);
                proxyRef[i] = null;
            }

            proxyPublisher = new Timer(PublishProxy);
        }

        /// <inheritdoc />
        public async Task Start()
        {
            if (isRunning)
            {
                return;
            }

            if (!orleansClient.IsInitialized)
            {
                await orleansClient.Connect();
            }

            await transactionManager.StartAsync();

            isRunning = true;

            //
            // Signal immediate change
            //

            proxyPublisher.Change(TimeSpan.Zero, Timeout.InfiniteTimeSpan);
        }

        /// <inheritdoc />
        public async Task Stop()
        {
            if (!isRunning)
            {
                return;
            }

            // Disable the timer
            proxyPublisher.Change(Timeout.Infinite, Timeout.Infinite);

            await orleansClient?.Close();

            await transactionManager.StopAsync();

            isRunning = false;
        }

        /// <inheritdoc />
        public void Dispose()
        {
            this.Dispose(true);

            GC.SuppressFinalize(this);
        }

        private void Dispose(bool disposing)
        {
            if (disposing)
            {
                proxyPublisher?.Dispose();
            }
        }

        private async void PublishProxy(object arg)
        {
            if (isRunning)
            {
                for (var i = 0; i < proxy.Length; i++)
                {
                    if (proxyRef[i] == null)
                    {
                        proxyRef[i] = internalgrainFactory.CreateObjectReference<ITransactionManagerProxy>(proxy[i]);
                    }

                    var directory = orleansClient.GetGrain<ITMProxyDirectoryGrain>(i);

                    await directory.SetReference(proxyRef[i]);
                }

                proxyPublisher.Change(proxyPublishInterval, Timeout.InfiniteTimeSpan);
            }
        }
    }
}
