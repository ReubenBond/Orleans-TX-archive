using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.WindowsAzure;
using Microsoft.WindowsAzure.ServiceRuntime;
using Microsoft.WindowsAzure.Storage;
using Orleans.Transactions.Host;
using System.IO;

namespace TransactionManager
{
    public class WorkerRole : RoleEntryPoint
    {
        private AzureTransactionManager tm; 

        public override void Run()
        {
            Trace.TraceInformation("TransactionManager is running");

            tm.Run();
        }

        public override bool OnStart()
        {
            ThreadPool.SetMinThreads(50, 50);
            ServicePointManager.DefaultConnectionLimit = 200;
            ServicePointManager.UseNagleAlgorithm = false;
            Trace.Listeners.Add(new TextWriterTraceListener("tm_log.txt"));

            AppDomain.CurrentDomain.UnhandledException += MyHandler;

            tm = new AzureTransactionManager();
            FileInfo fi = new FileInfo("config.xml");
            return tm.Start(); 
        }

        public override void OnStop()
        {
            tm.Stop();
        }

        static void MyHandler(object sender, UnhandledExceptionEventArgs args)
        {
            Exception e = (Exception)args.ExceptionObject;
            Trace.TraceError("Unhandled Exception : " + e.Message);
            Trace.TraceError(e.ToString());
            Trace.Flush();
            Environment.Exit(1);
        }
    }
}
