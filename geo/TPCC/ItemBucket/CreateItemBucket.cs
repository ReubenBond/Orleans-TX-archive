using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Collections.Specialized;
using Orleans.Concurrency;

namespace TPCC.Operations.ItemBucket
{
    [Serializable, Immutable]
    public class CreateItemBucket : ItemBucketOperation, IUpdateOperation<ItemBucketState, bool>
    {
        public SortedDictionary<string, ItemLine> ItemDict { get; set; }

        public bool Execute(ItemBucketState state)
        {
            state.Items = ItemDict;
            return true;
        }
    }
}