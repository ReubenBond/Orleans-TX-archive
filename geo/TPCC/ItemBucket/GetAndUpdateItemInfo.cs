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
    public class GetAndUpdateItemInfo : ItemBucketOperation, IUpdateOperation<ItemBucketState, GetAndUpdateItemInfo.Response>
    {
        public string ItemId { get; set; }
        public string StockData { get; set; }

        [Serializable]
        public struct Response
        {
            public double ItemPrice;
            public string ItemName;
            public string ItemData;
        }

        public Response Execute(ItemBucketState state)
        {
            //following section 2.4.1.1 of the spec (almost at the end of the subsection)
            if (this.StockData.Contains("original") && state.Items[ItemId].ItemData.Contains("original"))
            {
                state.Items[ItemId].ItemData = "original-B";
            }
            else
            {
                state.Items[ItemId].ItemData = "original-G";
            }

            return new Response() {
                ItemPrice = state.Items[ItemId].ItemPrice,
                ItemName = state.Items[ItemId].ItemName,
                ItemData = state.Items[ItemId].ItemData
            };
        }
    }
}