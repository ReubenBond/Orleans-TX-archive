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
    public class CreateItemBucket : ItemBucketOperation, IMixedOperation<ItemBucketState, bool>
    {
        public SortedDictionary<string, ItemLine> ItemDict { get; set; }

        public bool Execute(ItemBucketState state)
        {
            state.Items = ItemDict;
            return true;
        }

        public async Task Invoke(IContext context)
        {
            await context.Perform(this);
        }
    }
}