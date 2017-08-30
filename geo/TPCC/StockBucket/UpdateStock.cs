using GeoBenchmarks.Operations;
using Orleans.Concurrency;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations.StockBucket
{
    // Updates the stock value and returns stock info.
    [Serializable, Immutable]
    public class UpdateStock : StockBucketOperation, IMixedOperation<StockBucketState, Tuple<string, string>>
    {
        public string ItemId;
        public string DistrictId { get; set; }
        public int Quantity { get; set; }
        public Tuple<string, string> Execute(StockBucketState state)
        {
            if ((state.Stock[ItemId].Quantity - Quantity) < 10)
                state.Stock[ItemId].Quantity += 91 - Quantity;
            else
                state.Stock[ItemId].Quantity -= Quantity;
            int DistrictNumber = Convert.ToInt32(DistrictId[DistrictId.Length - 1].ToString());
            return new Tuple<string, string>(state.Stock[ItemId].StockData, state.Stock[ItemId].StockInfoPerDistrict.ElementAt(DistrictNumber));
        }
    }
}