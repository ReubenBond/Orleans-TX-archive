using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Collections.Specialized;
using Orleans.Concurrency;

namespace TPCC.Operations.Stock
{
    /// <summary>
    /// Information stored for each item at each warehouse.
    /// </summary>
    [Serializable]
    public struct StockState
    {
        public int Quantity { get; set; }
        public string[] StockInfoPerDistrict { get; set; }
        public string StockData { get; set; }
        public double YTD { get; set; }
        public int OrderCount { get; set; }
        public int RemoteCount { get; set; }
    }

    /// <summary>
    /// Base class for all operations targeting stock entries.
    /// </summary>
    [Serializable, Immutable]
    public abstract class StockOperation : IStorageOperation<StockState>
    {
        public string Key => StockId;

        public string StockId { get; set; }
    }

   
}
