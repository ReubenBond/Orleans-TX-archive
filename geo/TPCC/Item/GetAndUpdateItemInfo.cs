using GeoBenchmarks.Operations;
using System;
using Orleans.Concurrency;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations.Item
{
    [Serializable, Immutable]
    public class GetAndUpdateItemInfo : ItemOperation, IUpdateValueOperation<ItemState, GetAndUpdateItemInfo.Response>
    {
        public string StockData { get; set; }

        [Serializable]
        public struct Response
        {
            public double ItemPrice;
            public string ItemName;
            public string ItemData;
        }
        
        public Response Execute(ItemState state, out ItemState newState)
        {
            newState = state;

            //following section 2.4.1.1 of the spec (almost at the end of the subsection)
            if (StockData.Contains("original") && state.ItemData.Contains("original"))
            {
                newState.ItemData = "original-B";
            }
            else
            {
                newState.ItemData = "original-G";
            }

            return new Response()
            {
                ItemPrice = newState.ItemPrice,
                ItemName = newState.ItemName,
                ItemData = newState.ItemData
            };
        }
    }
}