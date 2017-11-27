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
    public class UpdateStock : StockOperation, IUpdateValueOperation<StockState, UpdateStock.Response>
    {
        public string DistrictId { get; set; }
        public int Quantity { get; set; }

        [Serializable]
        public struct Response
        {
            public string StockData;
            public string DistrictInfo;
        }

        public Response Execute(StockState state, out StockState newState)
        {
            newState = state;

            if ((state.Quantity - Quantity) < 10)
            {
                newState.Quantity += 91 - Quantity;
            }
            else
            {
                newState.Quantity -= Quantity;
            }

            int DistrictNumber = Convert.ToInt32(DistrictId[DistrictId.Length - 1].ToString());

            return new UpdateStock.Response()
            {
                StockData = state.StockData,
                DistrictInfo = state.StockInfoPerDistrict.ElementAt(DistrictNumber)
            };
        }
    }
}