using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Orleans.Transactions
{
    public class TransactionService : MarshalByRefObject
    {
        private TransactionManager tm;
        private TransactionManagerProxy[] proxy;
        private ITransactionManagerProxy[] proxyRef;

        private Timer proxyPublisher;
        private volatile bool running;

        public TransactionService(TransactionsConfiguration config)
        {
            tm = new TransactionManager(config);
            proxy = new TransactionManagerProxy[config.TransactionManagerProxyCount];

            proxyRef = new ITransactionManagerProxy[config.TransactionManagerProxyCount];

            for (int i = 0; i < proxy.Length; i++)
            {
                proxy[i] = new TransactionManagerProxy(tm);
                proxyRef[i] = null;
            }

            proxyPublisher = new Timer(PublishProxy);
            running = false;
        }

        public void Start()
        {
            tm.Start();
            running = true;
            proxyPublisher.Change(TimeSpan.FromMilliseconds(0), TimeSpan.FromMilliseconds(-1));
        }

        public void Stop()
        {
            running = false;
        }

        private async void PublishProxy(object arg)
        {
            if (running)
            {
                for (int i = 0; i < proxy.Length; i++)
                {
                    if (proxyRef[i] == null)
                    {
                        proxyRef[i] = await TransactionManagerProxyFactory.CreateObjectReference(proxy[i]);
                    }
                }

                for (int i = 0; i < proxy.Length; i++)
                {
                    var directory = TMProxyDirectoryGrainFactory.GetGrain(i);

                    await directory.SetReference(proxyRef[i]);
                }

                proxyPublisher.Change(TimeSpan.FromSeconds(5), TimeSpan.FromMilliseconds(-1));
            }
        }
    }
}
