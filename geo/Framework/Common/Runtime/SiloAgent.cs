using GeoBenchmarks.Common;
using Microsoft.WindowsAzure.Storage.Blob;
using Microsoft.WindowsAzure.Storage.RetryPolicies;
using Orleans.Providers;
using Orleans.Runtime;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GeoBenchmarks.Common.Runtime
{
    public class SiloAgent : IControllable, IBootstrapProvider
    {
        public string Name { get; private set; }
        public Logger logger { get; private set; }

        public enum Commands
        {
            CopyLog = 1,
            StartInit = 2,
            EndInit = 3
        }

        public static string ProviderName = "SiloAgent";

        public Task Close()
        {
            logger.Info("Close Name={0}", Name);
            return Task.CompletedTask;
        }

        public async Task<object> ExecuteCommand(int command, object arg)
        {
            switch ((Commands)command)
            {
                case Commands.CopyLog:
                    await CopyLog((TestCoordinates) arg);
                    return true;

                case Commands.StartInit:
                    RuntimeConfiguration.Instance.InitMode = true;
                    return true;

                case Commands.EndInit:
                    RuntimeConfiguration.Instance.InitMode = false;
                    return true;

                default:
                    throw new NotImplementedException();
            }
        }

        public Task Init(string name, IProviderRuntime providerRuntime, IProviderConfiguration config)
        {
            Name = name;
            logger = providerRuntime.GetLogger(GetType().Name);
            logger.Info("Init Name={0} Machine={1}", Name, Environment.MachineName);
            return Task.CompletedTask;
        }

        private async Task CopyLog(TestCoordinates coordinates)
        {
            TimeSpan backOffPeriod = TimeSpan.FromSeconds(2);
            int retryCount = 3;
            BlobRequestOptions bro = new BlobRequestOptions()
            {
                ParallelOperationThreadCount = 8,
                RetryPolicy = new ExponentialRetry(backOffPeriod, retryCount),
            };

            var testdir = await TestResultStorage.GetOrCreateTestDirectory(coordinates.testname, bro);
            var machinedir = testdir.GetDirectoryReference(SecUtility.Escape(Environment.MachineName));

            string[] logs = Directory.GetFiles(Environment.CurrentDirectory, "*.log");
            for(int i = 0; i < logs.Length; i++)
            {
                var file = logs[i];
                var destinationblob = machinedir.GetBlockBlobReference(SecUtility.Escape($"{i}.log"));
                logger.Info($"Copying log {file} to {destinationblob.Uri}");

                destinationblob.StreamWriteSizeInBytes = 4 * 1024 * 1024; //1MB
 
                //destinationblob.UploadFromFile(file);

                var inStream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                destinationblob.UploadFromStream(inStream, null, bro);
            }
        }
    }
}
