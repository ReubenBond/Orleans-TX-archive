using Operations;
using System;
using System.Collections.Generic;
using Orleans.Concurrency;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations.Item
{
    /// <summary>
    /// Base class for all operations targeting item information.
    /// </summary>
    [Serializable]
    public abstract class ItemOperation : StorageOperation<ItemState>
    {
        /// <summary>
        /// Items are keyed by an item id.
        /// </summary>
        public override string Key => ItemId;

        /// <summary>
        /// format: I00034
        /// </summary>
        public string ItemId { get; set; }
    }
}
