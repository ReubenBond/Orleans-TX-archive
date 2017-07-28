using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations.Item
{
    [Serializable]
    public class GetItemInfo : ItemOperation, IReadOperation<ItemState, Tuple<float, string, string>>
    {
        public string StockData;
        public Tuple<float, string, string> Execute(ItemState state)
        { //following section 2.4.1.1 of the spec (almost at the end of the subsection)
            if (this.StockData.Contains("original") && state.ItemData.Contains("original")){
                state.ItemData = "original-B";
            }
            else
            {
                state.ItemData = "original-G";
            }
            return new Tuple<float, string, string>(state.ItemPrice, state.ItemName, state.ItemData);
        }
    }
}