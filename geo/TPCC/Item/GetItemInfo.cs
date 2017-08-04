using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations.Item
{
    [Serializable]
    public class GetItemInfo : ItemOperation, IReadOperation<ItemState, Tuple<double, string, string, bool>>
    {
        public string StockData { get; set; }

        public Tuple<double, string, string, bool> Execute(ItemState state)
        { //following section 2.4.1.1 of the spec (almost at the end of the subsection)
            try
            {
                if (this.StockData.Contains("original") && state.ItemData.Contains("original"))
                {
                    state.ItemData = "original-B";
                }
                else
                {
                    state.ItemData = "original-G";
                }
                return new Tuple<double, string, string, bool>(state.ItemPrice, state.ItemName, state.ItemData, true);
            }
            catch (Exception e)
            {
                return new Tuple<double, string, string, bool>(0, "", e.StackTrace, false);
            }
        }
    }
}