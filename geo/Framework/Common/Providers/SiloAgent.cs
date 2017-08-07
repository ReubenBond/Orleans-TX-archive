using GeoBenchmarks.Common;
using Orleans.Providers;
using Orleans.Runtime;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GeoBenchmarks.Common.Providers
{
    public class SiloAgent : IControllable, IBootstrapProvider
    {
        public string Name { get; private set; }
        public Logger logger { get; private set; }

        public enum Commands
        {
            CopyLog = 1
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
            var testdir = await TestResultStorage.GetOrCreateTestDirectory(coordinates.testname);
            var scenariodir = testdir.GetDirectoryReference(coordinates.scenarioname);
            var destinationblob = scenariodir.GetBlockBlobReference(SecUtility.Escape(Environment.MachineName));

            logger.Info($"Copying log to {destinationblob.Uri}");

            //TODO copy the log file to the destinationblob

        }
    }
}
