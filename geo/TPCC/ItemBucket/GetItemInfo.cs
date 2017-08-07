using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations.ItemBucket
{
    [Serializable]
    public class GetItemInfo : ItemBucketOperation, IReadOperation<ItemBucketState, Tuple<double, string, string, bool>>
    {
        public string itemId { get; set; }
        public string StockData { get; set; }

        public Tuple<double, string, string, bool> Execute(ItemBucketState state)
        { //following section 2.4.1.1 of the spec (almost at the end of the subsection)
            try
            {
                ItemLine ItemLine = state.Items[itemId];
                if (this.StockData.Contains("original") && ItemLine.ItemData.Contains("original"))
                {
                    ItemLine.ItemData = "original-B";
                }
                else
                {
                    ItemLine.ItemData = "original-G";
                }
                state.Items[itemId] = ItemLine; // is this necessary?
                return new Tuple<double, string, string, bool>(ItemLine.ItemPrice, ItemLine.ItemName, ItemLine.ItemData, true);
            }
            catch (Exception e)
            {
                return new Tuple<double, string, string, bool>(0, "", e.StackTrace, false);
            }
        }
    }
}