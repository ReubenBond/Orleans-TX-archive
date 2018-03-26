using Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Orleans.Concurrency;


namespace TPCC.Operations.DistrictNewOrderQueue
{
    /// <summary>
    /// Base class for all operations targeting new-order-queues.
    /// </summary>
    [Serializable, Immutable]
    public abstract class DistrictNewOrderQueueOperation : StorageOperation<DistrictNewOrderQueueState>
    {
        /// <summary>
        /// Districts are keyed by the district order queue id
        /// </summary>
        public override string Key => NewDistrictOrderQueueId;

        /// <summary>
        /// format WNN-DN-NOQ, 
        /// example: W00-D0-NOQ is district 1's orders queue in warehouse1
        /// </summary>
        public string NewDistrictOrderQueueId { get; set; }
    }

}
