using GeoBenchmarks.Operations;
using System;
using Orleans.Concurrency;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations.ItemBucket
{
    [Serializable, Immutable]
    public class GetAndUpdateItemInfo : ItemBucketOperation, IMixedOperation<ItemBucketState, Tuple<double, string, string>>
    {
        public string itemId { get; set; }
        public string StockData { get; set; }

        public Tuple<double, string, string> Execute(ItemBucketState state)
        { //following section 2.4.1.1 of the spec (almost at the end of the subsection)
            if (this.StockData.Contains("original") && state.Items[itemId].ItemData.Contains("original"))
                state.Items[itemId].ItemData = "original-B";
            else
                state.Items[itemId].ItemData = "original-G";
            return new Tuple<double, string, string>(state.Items[itemId].ItemPrice, state.Items[itemId].ItemName, state.Items[itemId].ItemData);
        }
    }
}