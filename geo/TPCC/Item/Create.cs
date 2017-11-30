using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Collections.Specialized;
using Orleans.Concurrency;

namespace TPCC.Operations.Item
{
    [Serializable, Immutable]
    public class Create : ItemOperation, IUpdateValueOperation<ItemState>
    {
        public ItemState InitialState { get; set; }

        public void Execute(ItemState state, out ItemState newState)
        {
            newState = InitialState;
        }
    }
}