using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.WindowsAzure;
using Microsoft.WindowsAzure.Diagnostics;
using Microsoft.WindowsAzure.ServiceRuntime;
using Microsoft.WindowsAzure.Storage;
using Orleans.Runtime.Host;

namespace Silo
{
    public class WorkerRole : RoleEntryPoint
    {

        private AzureSilo silo; 

        public override void Run()
        {
            Trace.TraceInformation("Silo is running");

            silo.Run();
        }

        public override bool OnStart()
        {
            ThreadPool.SetMinThreads(100, 100);
            ServicePointManager.DefaultConnectionLimit = 100;
            ServicePointManager.UseNagleAlgorithm = false;

            silo = new AzureSilo();

            return silo.Start(RoleEnvironment.DeploymentId, RoleEnvironment.CurrentRoleInstance); 
        }

        public override void OnStop()
        {
            Trace.TraceInformation("Silo is stopping");

            silo.Stop();

            Trace.TraceInformation("Silo has stopped");
        }

    }
}
