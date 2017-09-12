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
    public class UpdateStock : StockBucketOperation, IUpdateOperation<StockBucketState, UpdateStock.Response>
    {
        public string ItemId { get; set; }
        public string DistrictId { get; set; }
        public int Quantity { get; set; }

        [Serializable]
        public struct Response
        {
            public string StockData;
            public string DistrictInfo;
        }

        public UpdateStock.Response Execute(StockBucketState state)
        {
            if ((state.Stock[ItemId].Quantity - Quantity) < 10)
            {
                state.Stock[ItemId].Quantity += 91 - Quantity;
            }
            else
            {
                state.Stock[ItemId].Quantity -= Quantity;
            }

            int DistrictNumber = Convert.ToInt32(DistrictId[DistrictId.Length - 1].ToString());

            return new UpdateStock.Response()
            {
                StockData = state.Stock[ItemId].StockData,
                DistrictInfo = state.Stock[ItemId].StockInfoPerDistrict.ElementAt(DistrictNumber)
            };
        }
    }
}