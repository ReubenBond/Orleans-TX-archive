using Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Collections.Specialized;
using Orleans.Concurrency;

namespace TPCC.Operations.Warehouse
{
    /// <summary>
    /// Base class for all operations targeting the warehouse
    /// </summary>
    [Serializable, Immutable]
    public abstract class WarehouseOperation : StorageOperation<WarehouseState>, IStorageOperation<WarehouseState>
    {
        /// <summary>
        /// Warehouses are keyed by the warehouse id
        /// </summary>
        public override string Key => WarehouseId;

        // format WNN, e.g., warehouse 1's ID: W01
        public string WarehouseId { get; set; }

        public override bool CommutesWith(IStorageOperation op)
        {
            return true; // all warehouse operations in TPCC commute
        }
    }

}
