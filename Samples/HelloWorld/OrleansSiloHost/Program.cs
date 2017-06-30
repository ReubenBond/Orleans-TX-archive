using System;
using Orleans.Runtime.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Orleans.EventSourcing.Transactions;
using Orleans.Transactions;

namespace OrleansSiloHost
{
    /// <summary>
    /// Orleans test host
    /// </summary>
    public class Program
    {
        private static OrleansHostWrapper hostWrapper;
        static int Main(string[] args)
        {
            int exitCode = StartSilo(args);

            Console.WriteLine("Press Enter to terminate...");
            Console.ReadLine();

            exitCode += ShutdownSilo();

            //either StartSilo or ShutdownSilo failed would result on a non-zero exit code. 
            return exitCode;
        }


        private static int StartSilo(string[] args)
        {
            // define the cluster configuration
            var config = ClusterConfiguration.LocalhostPrimarySilo();

            // use memory storage provider as the default
            config.AddMemoryStorageProvider("Default");

            // use state-based log-consistency-provider as the default
            config.AddStateStorageBasedLogConsistencyProvider("Default");

            // add startup class
            config.UseStartupType<Program.Startup>();

            hostWrapper = new OrleansHostWrapper(config, args);
            return hostWrapper.Run();
        }

        public class Startup
        {
            public IServiceProvider ConfigureServices(IServiceCollection services)
            {
                // we need the transactional state facets
                services.AddTransient(typeof(ITransactionalState<>), typeof(TransactionalState<>));

                // we need the transactional journaled state facets
                services.AddTransient(typeof(ITransactionalJournaledState<,>), typeof(TransactionalJournaledState<,>));

                // we use the memory transaction log storage
                services.AddSingleton(typeof(ITransactionLogStorage), typeof(MemoryTransactionLogStorage));

                return services.BuildServiceProvider();
            }
        }

        private static int ShutdownSilo()
        {
            if (hostWrapper != null)
            {
                return hostWrapper.Stop();
            }
            return 0;
        }
    }
}
