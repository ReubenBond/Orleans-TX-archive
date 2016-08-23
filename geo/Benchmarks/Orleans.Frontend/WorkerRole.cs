using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Threading;
using Microsoft.WindowsAzure;
using Microsoft.WindowsAzure.Storage;
using Microsoft.WindowsAzure.ServiceRuntime;
using System.ServiceModel;
using System.ServiceModel.Description;
using System.Threading.Tasks;
using System.IO;
using Orleans;
using Orleans.Runtime.Host;
using GeoBenchmarks.Common;
using Orleans.Runtime;
using GeoBenchmarks;

namespace Orleans.Frontend
{
    public class WorkerRole : RoleEntryPoint
    {
        public override bool OnStart()
        {
            Trace.WriteLine("Portal: WorkerRole.OnStart Called");

            ServicePointManager.DefaultConnectionLimit = 200;
            ServicePointManager.UseNagleAlgorithm = false;

            return base.OnStart();
        }


        private readonly CancellationTokenSource cancellationTokenSource = new CancellationTokenSource();
        private readonly ManualResetEvent runCompleteEvent = new ManualResetEvent(false);

        public override void Run()
        {
            Trace.WriteLine("Portal: Workerrole Run");

            try
            {
                this.RunAsync(this.cancellationTokenSource.Token).Wait();
            }
            finally
            {
                this.runCompleteEvent.Set();
            }
        }

        public override void OnStop()
        {
            Trace.WriteLine("Portal: Stopping Load Generator");

            this.cancellationTokenSource.Cancel();
            this.runCompleteEvent.WaitOne();

            Trace.WriteLine("Portal: Stopped");

            base.OnStop();
        }

        public async Task RunAsync(CancellationToken cancellationToken)
        {
            // start orleans client
            Trace.WriteLine("Portal: Starting Orleans Client");
            if (!AzureClient.IsInitialized)
            {
                FileInfo clientConfigFile = AzureConfigUtils.ClientConfigFileLocation;
                if (!clientConfigFile.Exists)
                {
                    throw new FileNotFoundException(string.Format("Cannot find Orleans client config file for initialization at {0}", clientConfigFile.FullName), clientConfigFile.FullName);
                }
                AzureClient.Initialize(clientConfigFile);
            }
            Trace.WriteLine("Portal: Orleans Client Started.");

            // create benchmark list
            var benchmarklist = new BenchmarkList();

            Trace.WriteLine("Portal: Startup complete");

            Trace.WriteLine("Portal: Running");

            var conductor = Config.GetConductor();

            var desiredconf = Config.GetMultiCluster();

            // set mc configuration if necessary
            while (true)
            {
                try
                {
                    Trace.WriteLine("Portal: contacting mgt grain");

                    var systemManagement = GrainClient.GrainFactory.GetGrain<IManagementGrain>(0);

                    var conf = systemManagement.GetMultiClusterConfiguration().Result;

                    Trace.WriteLine("Portal: current mc conf is " + (conf == null ? "null" : conf.ToString()));

                    if (conf != null && string.Join(",", conf.Clusters) == desiredconf)
                        break;

                    Trace.WriteLine("Portal: injecting new mc conf: " + desiredconf);

                    var cfg = await systemManagement.InjectMultiClusterConfiguration(desiredconf.Split(','), "by lg " + RoleEnvironment.CurrentRoleInstance.Id);

                    Trace.WriteLine("Portal: inject mc conf successful: " + cfg);

                    break;
                }
                catch (Exception e)
                {
                    Trace.WriteLine("Portal: inject mc conf failed: " + e);

                    System.Threading.Thread.Sleep(10000);
                }
            }

            // run the load generator

            Trace.WriteLine("Portal: Starting Load Generator");

            var lgid = Config.GetClusterId() + "-" + RoleEnvironment.CurrentRoleInstance.Id;

            var lg = new Orleans.FrontEnd.LoadGenerator(lgid, benchmarklist.ByName);

            await lg.RunAsync(cancellationToken);
        }      
    }
}

