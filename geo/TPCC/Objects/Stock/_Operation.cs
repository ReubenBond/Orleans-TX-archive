using Operations;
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
    /// Base class for all operations targeting stock entries.
    /// </summary>
    [Serializable, Immutable]
    public abstract class StockOperation : StorageOperation<StockState>
    {
        public override string Key => StockId;

        public string StockId { get; set; }
    }

   
}
