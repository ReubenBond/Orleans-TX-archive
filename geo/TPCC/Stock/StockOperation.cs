using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations.Stock
{
    [Serializable]
    public abstract class StockOperation : IStorageOperation<StockState>
    {
        /// <summary>
        /// GrainId and Tpc-c addressable ID
        /// Should be of the form: WNN-INNNNN-S: add an -S at the end of an item ID
        /// example: W00-I55000-S is item 55001 from at warehouse1
        /// </summary>
        public string StockId;

        public string Key => StockId;
    }

    [Serializable]
    public class StockState
    {
        public int ItemStock;
        public List<string> StockInfoPerDistrict;
        public string StockData;
        public double YTD;
        public int OrderCount;
        public int RemoteCount;
    }
}
