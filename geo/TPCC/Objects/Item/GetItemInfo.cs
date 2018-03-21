using Operations;
using System;
using Orleans.Concurrency;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations.Item
{
    [Serializable, Immutable]
    public class GetItemInfo : ItemOperation, IReadValueOperation<ItemState, GetItemInfo.Response>
    {
     
        [Serializable]
        public struct Response
        {
            public double ItemPrice;
            public string ItemData;
        }

        public Response Execute(ItemState state)
        {
            return new Response()
            {
                ItemPrice = state.ItemPrice,
                ItemData = state.ItemData
            };
        }
    }
}