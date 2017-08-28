using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using Orleans.Concurrency;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations.ItemBucket
{
    [Serializable, Immutable]
    public abstract class ItemBucketOperation : IStorageOperation<ItemBucketState>
    {
        /// <summary>
        /// GrainId and Tpc-c addressable ID
        /// Should be of the form: WNN-INNNNN, 
        /// example: W00-I55000 is item 55001 from at warehouse1
        /// </summary>
        public string ItemBucketId { get; set; }

        public string Key => ItemBucketId;
    }

    [Serializable]
    public class ItemLine
    {
        public double ItemPrice { get; set; }
        public string ImageId { get; set; }
        public string ItemName { get; set; }
        public string ItemData { get; set; }
    }

    [Serializable]
    public class ItemBucketState
    {
        public SortedDictionary<string, ItemLine> Items { get; set; }

    }
}
