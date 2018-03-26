using Operations;
using Orleans.Concurrency;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations.Stock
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
            public int StockQuantity;
            public string DistrictInfo;
            public double ItemPrice;
            public char BrandGeneric;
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

            newState.YTD = state.YTD + Quantity;
            newState.OrderCount = state.OrderCount + 1;
            if (Support.getWarehousePrefix(DistrictId) != Support.getWarehousePrefix(this.StockId))
            {
                newState.RemoteCount = state.RemoteCount + 1;
            }

            return new UpdateStock.Response()
            {
                StockData = state.StockData,
                StockQuantity = state.Quantity,
                DistrictInfo = state.StockInfoPerDistrict.ElementAt(DistrictNumber),
                ItemPrice = state.ItemPrice,
                BrandGeneric = state.BrandGeneric
            };
        }
    }
}