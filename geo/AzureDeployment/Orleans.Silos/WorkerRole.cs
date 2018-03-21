//*********************************************************//
//    Copyright (c) Microsoft. All rights reserved.
//    
//    Apache 2.0 License
//    
//    You may obtain a copy of the License at
//    http://www.apache.org/licenses/LICENSE-2.0
//    
//    Unless required by applicable law or agreed to in writing, software 
//    distributed under the License is distributed on an "AS IS" BASIS, 
//    WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or 
//    implied. See the License for the specific language governing 
//    permissions and limitations under the License.
//
//*********************************************************

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using Microsoft.WindowsAzure.ServiceRuntime;
using Orleans.Providers;
using Orleans.Runtime.Configuration;
using Orleans.Runtime.Host;
using static Orleans.Runtime.Configuration.GlobalConfiguration;
using GeoBenchmarks.Common;
using GeoBenchmarks.Common.Runtime;
using Microsoft.Extensions.DependencyInjection;
using Orleans.EventSourcing.Transactions;
using Orleans.Transactions;
using Operations;

namespace Orleans.Azure.Silos
{
    public class WorkerRole : RoleEntryPoint
    {
        private const string DATA_CONNECTION_STRING_KEY = "DataConnectionString";

        private AzureSilo orleansAzureSilo;

        public WorkerRole()
        {
            System.Console.WriteLine("OrleansAzureSilos-Constructor called");
        }

        private GeoBenchmarks.Common.IGeoConfiguration geoconfiguration;
        private string clusterid;

        public override bool OnStart()
        {
            Trace.WriteLine("OrleansAzureSilos-OnStart called", "Information");

            Trace.WriteLine("OrleansAzureSilos-OnStart Initializing config", "Information");

            // The following do usually significantly improve write throughput for Azure storage
            ServicePointManager.DefaultConnectionLimit = 200;
            ServicePointManager.UseNagleAlgorithm = false;
            //ServicePointManager.Expect100Continue = false;

            // For information on handling configuration changes see the MSDN topic at http://go.microsoft.com/fwlink/?LinkId=166357.
            RoleEnvironment.Changing += RoleEnvironmentChanging;
            SetupEnvironmentChangeHandlers();

            clusterid = Config.GetClusterId();
            geoconfiguration = Config.GetConfiguration();

            Trace.WriteLine(string.Format("OrleansAzureSilos-OnStart cluster {0} geo-configuration {1}", clusterid, Config.Print()), "Information");

            bool ok = base.OnStart();

            Trace.WriteLine("OrleansAzureSilos-OnStart called base.OnStart ok=" + ok, "Information");

            return ok;
        }

        public override void Run()
        {
            Trace.WriteLine("OrleansAzureSilos-Run entry point called", "Information");

            Trace.WriteLine(string.Format("OrleansAzureSilos-Run Starting Orleans silo"), "Information");

            var config = new ClusterConfiguration();

            config.LoadFromFile("OrleansConfiguration.xml");

            var localstorageaccount = Config.GetLocalStorageConnectionString();
            config.Globals.DataConnectionString = localstorageaccount;

            config.Globals.ResponseTimeout = TimeSpan.FromMinutes(100);

            // configure multi-cluster network
            config.Globals.ClusterId = clusterid;
            config.Globals.ServiceId = geoconfiguration.GetServiceId();
            var gossipchannels = geoconfiguration.GetClusters()
                .Select(kvp => new GossipChannelConfiguration()
                {
                    ChannelType = GossipChannelType.AzureTable,
                    ConnectionString = kvp.Value
                });
            config.Globals.GossipChannels = gossipchannels.ToList();
                        config.Globals.ResponseTimeout = TimeSpan.FromMinutes(100);

            // configure storage providers
            config.AddMemoryStorageProvider("MemoryStore", 100);
            config.AddAzureTableStorageProvider("GlobalStore", Config.GetConductorStorageConnectionString());
            config.AddAzureTableStorageProvider("LocalStore", localstorageaccount);
            //config.AddAzureTableStorageProvider("Default", localstorageaccount);
            //config.AddMemoryStorageProvider("Default");
            //config.UseMemoryTransactionLog();

            //config.AddStateStorageBasedLogConsistencyProvider("StateStorage");
            //config.AddLogStorageBasedLogConsistencyProvider("LogStorage");
            //config.AddStateStorageBasedLogConsistencyProvider("Default");

            // defaults
            config.AddSimulationStorageProvider("Default");

            if (!RuntimeConfiguration.Instance.SimulateIncrementalStoragePrecisely)
            {
                config.AddSimulationLogConsistencyProvider("Default", RuntimeConfiguration.Instance.SimulatedStorageDelay);
            }
            else
            {
                config.AddCustomStorageInterfaceBasedLogConsistencyProvider("Default");
            }

            // configure TM algorithm
            config.Globals.Transactions.PerGrainTM = RuntimeConfiguration.Instance.UsePerGrainTM;
            config.Globals.Transactions.SelectTMByBatchSize = RuntimeConfiguration.Instance.SelectTMByBatchSize;
            config.Globals.Transactions.DisableEarlyLockRelease = RuntimeConfiguration.Instance.DisableEarlyLockRelease;

            // configure transaction manager storage
            config.UseSimulationTransactionLog();

            // bootstrap provider
            config.AddSiloAgentBootstrapProvider();

            // add startup class
            config.UseStartupType<Startup>();

            // It is IMPORTANT to start the silo not in OnStart but in Run.
            // Azure may not have the firewalls open yet (on the remote silos) at the OnStart phase.
            orleansAzureSilo = new AzureSilo();
            bool ok = orleansAzureSilo.Start(config, localstorageaccount);

            Trace.WriteLine("OrleansAzureSilos-Run Orleans silo started ok=" + ok, "Information");

            orleansAzureSilo.Run(); // Call will block until silo is shutdown
        }

        public class Startup
        {

            public IServiceProvider ConfigureServices(IServiceCollection services)
            {
                // we need the transactional state facets
                services.AddTransient(typeof(ITransactionalState<>), typeof(TransactionalState<>));
                services.AddTransient(typeof(ITransactionalState2<>), typeof(TransactionalState2<>));

                // we need the transactional journaled state facets
                services.AddTransient(typeof(ITransactionalJournaledState<,>), typeof(TransactionalJournaledState<,>));
                services.AddTransient(typeof(ITransactionalJournaledState2<,>), typeof(TransactionalJournaledState2<,>));

                // when not bypassing the custom storage provider entirely, then
                // we need providers for custom storage and custom transactional storage
                if (RuntimeConfiguration.Instance.SimulateIncrementalStoragePrecisely)
                {
                    services.AddSingleton<EventSourcing.CustomStorage.ICustomStorageProvider, SimulationJournaledStorageProvider>();
                    services.AddSimulationTransactionalStorageProvider("Default");
                }

                return services.BuildServiceProvider();
            }
        }

        public override void OnStop()
        {
            Trace.WriteLine("OrleansAzureSilos-OnStop called", "Information");
            if (orleansAzureSilo != null)
            {
                orleansAzureSilo.Stop();
            }
            RoleEnvironment.Changing -= RoleEnvironmentChanging;
            base.OnStop();
            Trace.WriteLine("OrleansAzureSilos-OnStop finished", "Information");
        }

        private static void RoleEnvironmentChanging(object sender, RoleEnvironmentChangingEventArgs e)
        {
            int i = 1;
            foreach (var c in e.Changes)
            {
                Trace.WriteLine(string.Format("RoleEnvironmentChanging: #{0} Type={1} Change={2}", i++, c.GetType().FullName, c));
            }

            // If a configuration setting is changing);
            if (e.Changes.Any((RoleEnvironmentChange change) => change is RoleEnvironmentConfigurationSettingChange))
            {
                // Set e.Cancel to true to restart this role instance
                e.Cancel = true;
            }
        }

        private static void SetupEnvironmentChangeHandlers()
        {
            // For information on handling configuration changes see the MSDN topic at http://go.microsoft.com/fwlink/?LinkId=166357.
        }

   
    }
}
