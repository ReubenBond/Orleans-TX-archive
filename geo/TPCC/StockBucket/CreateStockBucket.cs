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
    public class CreateStockBucket : StockBucketOperation, IMixedOperation<StockBucketState, bool>
    {
        public SortedDictionary<string, StockLine> ItemStockDict { get; set; }

        public bool Execute(StockBucketState state)
        {
            state.Stock = ItemStockDict;
            return true;
        }

        public async Task Invoke(IContext context)
        {
            await context.Perform(this);
        }
    }
}