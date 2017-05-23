using Orleans.Runtime.Configuration;
using System;
using System.Threading;

namespace Orleans.Transactions
{
    class Program
    {
        static void Main(string[] args)
        {
            using (var applicationStopCts = new CancellationTokenSource())
            {
                var done = new ManualResetEventSlim(false);

                var clientConfiguration = ClientConfiguration.LoadFromFile("ClientConfiguration.xml");

                var host = new TransactionManagerHostBuilder()
                    .UseConfiguration(clientConfiguration.Transactions)
                    .UseOrleansClientTransactionService(clientConfiguration)
                    .Build();

                Action shutdown = () =>
                {
                    if (!applicationStopCts.IsCancellationRequested)
                    {
                        Console.WriteLine("Application is shutting down...");

                        try
                        {
                            applicationStopCts.Cancel();
                        }
                        catch (ObjectDisposedException)
                        {
                        }
                    }

                    done.Wait();
                };

// TODO Update/remove for vNext as needed
//#if NETSTANDARD
//                var assemblyLoadContext = AssemblyLoadContext.GetLoadContext(typeof(TransactionManagerHost).GetTypeInfo().Assembly);
//                assemblyLoadContext.Unloading += context => shutdown();
//#elif NETSTANDARD1_3
//#else
//#error Target frameworks need to be updated.                
//#endif

                Console.CancelKeyPress += (sender, eventArgs) =>
                {
                    shutdown();

                    // Don't terminate the process immediately, wait for the Main thread to exit gracefully.
                    eventArgs.Cancel = true;
                };

                host.Run(applicationStopCts.Token);

                done.Set();
            }
        }
    }
}
