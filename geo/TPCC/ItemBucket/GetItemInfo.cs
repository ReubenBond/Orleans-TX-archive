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
                if (this.StockData.Contains("original") && state.Items[itemId].ItemData.Contains("original"))
                {
                    state.Items[itemId].ItemData = "original-B";
                }
                else
                {
                    state.Items[itemId].ItemData = "original-G";
                }
                return new Tuple<double, string, string, bool>(state.Items[itemId].ItemPrice, state.Items[itemId].ItemName, state.Items[itemId].ItemData, true);
            }
            catch (Exception e)
            {
                return new Tuple<double, string, string, bool>(0, "", e.StackTrace, false);
            }
        }
    }
}