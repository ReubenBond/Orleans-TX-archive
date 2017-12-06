using GeoBenchmarks.Operations;
using Orleans.Concurrency;
using System;
using System.Collections.Generic;
namespace TPCC.Operations.DistrictNewOrderQueue
{
 
    /// <summary>
    /// creates and initializes the district new order queue.
    /// used by init.
    /// </summary>
    [Serializable, Immutable]
    public class Create : DistrictNewOrderQueueOperation, IUpdateOperation<DistrictNewOrderQueueState>
    {
        /// <summary>
        /// The list is filled with initial contents
        /// </summary>
        public string[] InitialQueueContent { get; set; }

        public void Execute(DistrictNewOrderQueueState state)
        {
            state.NewOrderQueue = new Queue<string>(InitialQueueContent);
        }
    }
}