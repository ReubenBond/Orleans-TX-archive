using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Orleans.Concurrency;


namespace TPCC.Operations.DistrictNewOrderQueue
{
    /// <summary>
    /// The new-order queue keeps new, unprocessed orders of a district, used by the delivery transaction.
    /// </summary>
    [Serializable]
    public class DistrictNewOrderQueueState
    {
        public Queue<string> NewOrderQueue { get; set; }
    }

    /// <summary>
    /// Base class for all operations targeting new-order-queues.
    /// </summary>
    [Serializable, Immutable]
    public abstract class DistrictNewOrderQueueOperation : IStorageOperation<DistrictNewOrderQueueState>
    {
        /// <summary>
        /// Districts are keyed by the district order queue id
        /// </summary>
        public string Key => NewDistrictOrderQueueId;

        /// <summary>
        /// format WNN-DN-NOQ, 
        /// example: W00-D0-NOQ is district 1's orders queue in warehouse1
        /// </summary>
        public string NewDistrictOrderQueueId { get; set; }
    }

}
