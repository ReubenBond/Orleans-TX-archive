using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations.StockBucket
{
    [Serializable]
    public class UpdateStock : StockBucketOperation, IMixedOperation<StockBucketState, Tuple<bool, string, string>>
    {
        public string ItemId;
        public string DistrictId { get; set; }
        public int Quantity { get; set; }

        public Tuple<bool, string, string> Execute(StockBucketState state)
        {
            try
            {
                StockLine ItemStock = state.Stock[ItemId];
                if ((ItemStock.Quantity - Quantity)  < 10)
                {
                    ItemStock.Quantity += 91 - Quantity;
                }
                else
                {
                    ItemStock.Quantity -= Quantity;
                }
                state.Stock[ItemId] = ItemStock;
                int DistrictNumber = Convert.ToInt32(DistrictId[DistrictId.Length - 1].ToString());
                return new Tuple<bool, string, string>(true, ItemStock.StockData, ItemStock.StockInfoPerDistrict.ElementAt(DistrictNumber));
            }
            catch (Exception e)
            {

                return new Tuple<bool, string, string>(false, e.ToString(), "");
            }
        }
    }
}