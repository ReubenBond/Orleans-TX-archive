using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using Orleans.Concurrency;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations.Item
{
    [Serializable]
    public abstract class ItemOperation : IStorageOperation<ItemState>
    {
         public string ItemId { get; set; }

        public string Key => ItemId;
    }

    [Serializable]
    public struct ItemState
    {
        public double ItemPrice { get; set; }
        public string ImageId { get; set; }
        public string ItemName { get; set; }
        public string ItemData { get; set; }
    }

}
