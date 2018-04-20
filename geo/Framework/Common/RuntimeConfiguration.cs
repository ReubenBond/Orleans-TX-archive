using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GeoBenchmarks.Common
{
    [Serializable]
    public class RuntimeConfiguration
    {
        public static RuntimeConfiguration Instance = new RuntimeConfiguration()
        {
            UsePerGrainTM = true,
            SelectTMByBatchSize = true,
            SimulatedStorageDelay = 50,
            SimulatedTMLogDelay = 50,
            SimulateIncrementalStoragePrecisely = true,
            DisableEarlyLockRelease = false,
            ModelSerialization = false,
            ResponseTimeout = TimeSpan.FromMinutes(10)
        };

        public bool UsePerGrainTM { get; set; }

        public bool SelectTMByBatchSize { get; set; }

        public bool DisableEarlyLockRelease { get; set; }

        public int SimulatedStorageDelay { get; set; }

        public int SimulatedTMLogDelay { get; set; }

        public bool SimulateIncrementalStoragePrecisely { get; set; }

        public bool InitMode { get; set; }

        public bool ModelSerialization { get; set; }

        public TimeSpan ResponseTimeout { get; set; }
    }
}
