using GeoBenchmarks.Operations;
using Orleans.Concurrency;
using System;
using System.Collections.Generic;
namespace TPCC.Operations.DistrictNewOrderQueue
{
    //used by init.
    [Serializable]
    public class Create : DistrictNewOrderQueueOperation, IUpdateOperation<NewOrderQueueState>
    {
        public Queue<string> NewOrderQueue { get; set; }
        public void Execute(NewOrderQueueState state)
        {
            state.NewOrderQueue = NewOrderQueue;
        }
    }
}