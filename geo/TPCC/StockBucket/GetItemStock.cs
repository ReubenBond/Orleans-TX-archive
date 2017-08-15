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
    public class GetItemStock : StockBucketOperation, IReadOperation<StockBucketState, int>
    {
        public string itemId { get; set; }
        public int Execute(StockBucketState state)
        {
            return state.Stock[itemId].Quantity;
        }
    }
}