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
            SimulatedStorageDelay = 150,
            SimulateIncrementalStoragePrecisely = true
        };

        public bool UsePerGrainTM { get; set; }

        public bool SelectTMByBatchSize { get; set; }

        public int SimulatedStorageDelay { get; set; }

        public bool SimulateIncrementalStoragePrecisely { get; set; }
    }
}
