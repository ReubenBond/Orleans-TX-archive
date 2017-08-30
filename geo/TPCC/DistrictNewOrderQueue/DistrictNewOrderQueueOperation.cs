using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Orleans.Concurrency;


namespace TPCC.Operations.DistrictNewOrderQueue
{
    [Serializable, Immutable]
    public abstract class DistrictNewOrderQueueOperation : IStorageOperation<NewOrderQueueState>
    {
        // keeps new, unprocessed orders of a district, used by the delivery transaction.
        /// <summary>
        /// GrainId and Tpc-c addressable ID
        /// Should be of the form: WNN-DN-NOQ, example: W00-D0-NOQ is district 1's orders queue in warehouse1
        /// </summary>
        public string NewDistrictOrderQueueId { get; set; }

        public string Key => NewDistrictOrderQueueId;
    }

    [Serializable]
    public class NewOrderQueueState
    {
        public Queue<string> NewOrderQueue { get; set; }
    }
}
