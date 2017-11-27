using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Collections.Specialized;
using Orleans.Concurrency;

namespace TPCC.Operations.StockBucket
{
    [Serializable, Immutable]
    public class Create : StockOperation, IUpdateValueOperation<StockState>
    {
        public StockState InitialState { get; set; }

        public void Execute(StockState state, out StockState newState)
        {
            newState = InitialState;
        }
    }
}