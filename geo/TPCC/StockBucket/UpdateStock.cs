using GeoBenchmarks.Operations;
using Orleans.Concurrency;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations.StockBucket
{
    [Serializable, Immutable]
    public class UpdateStock : StockBucketOperation, IMixedOperation<StockBucketState, Tuple<bool, string, string>>
    {
        public string ItemId;
        public string DistrictId { get; set; }
        public int Quantity { get; set; }
        public Tuple<bool, string, string> Execute(StockBucketState state)
        {
            try
            {
                if ((state.Stock[ItemId].Quantity - Quantity)  < 10)
                {
                    state.Stock[ItemId].Quantity += 91 - Quantity;
                }
                else
                {
                    state.Stock[ItemId].Quantity -= Quantity;
                }
                int DistrictNumber = Convert.ToInt32(DistrictId[DistrictId.Length - 1].ToString());
                return new Tuple<bool, string, string>(true, state.Stock[ItemId].StockData, state.Stock[ItemId].StockInfoPerDistrict.ElementAt(DistrictNumber));
            }
            catch (Exception e)
            {

                return new Tuple<bool, string, string>(false, e.ToString(), "");
            }
        }
    }
}