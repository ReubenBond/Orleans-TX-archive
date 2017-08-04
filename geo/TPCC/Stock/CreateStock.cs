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
        public int ItemStock { get; set; }
        public int OrderCount { get; set; }
        public double YTD { get; set; }
        public int RemoteCount { get; set; }
        public List<string> StockDataPerDistrict { get; set; }
        public string Data { get; set; }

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