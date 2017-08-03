using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations.Stock
{
    [Serializable]
    public class CreateStock : StockOperation, IMixedOperation<StockState, bool>
    {
        public int ItemStock;
        public int OrderCount;
        public double YTD;
        public int RemoteCount;
        public List<string> StockDataPerDistrict;
        public string Data;

        public bool Execute(StockState state)
        {
            state.ItemStock = ItemStock;
            state.StockInfoPerDistrict = StockDataPerDistrict;
            state.YTD = YTD;
            state.OrderCount = OrderCount;
            state.RemoteCount = RemoteCount;
            state.StockData = Data;
            return true;
        }
    }
}