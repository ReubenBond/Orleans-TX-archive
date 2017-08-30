using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Collections.Specialized;
using Orleans.Concurrency;

namespace TPCC.Operations.StockBucket
{
    [Serializable, Immutable]
    public abstract class StockBucketOperation : IStorageOperation<StockBucketState>
    {
        /// <summary>
        /// GrainId and Tpc-c addressable ID
        /// Should be of the form: WNN-SBNNNN
        /// example: W00-SB5500
        /// </summary>
        public string StockBucketId { get; set; }

        public string Key => StockBucketId;
    }

    [Serializable]
    public class StockLine
    {
        public int Quantity { get; set; }
        public List<string> StockInfoPerDistrict { get; set; }
        public string StockData { get; set; }
        public double YTD { get; set; }
        public int OrderCount { get; set; }
        public int RemoteCount { get; set; }
    }

    [Serializable]
    public class StockBucketState
    {
        public SortedDictionary<string, StockLine> Stock { get; set; }
        
    }
}
