using GeoBenchmarks.Operations;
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
    /// The information stored for each warehouse
    /// </summary>
    [Serializable]
    public class WarehouseState
    {
        public double Tax { get; set; }
        public double YTD { get; set; }
        public String Name { get; set; }
        public String Street1 { get; set; }
        public String Street2 { get; set; }
        public String City { get; set; }
        public String State { get; set; }
        public String Zip { get; set; }
    }

    /// <summary>
    /// Base class for all operations targeting the warehouse
    /// </summary>
    [Serializable, Immutable]
    public abstract class WarehouseOperation : IStorageOperation<WarehouseState>
    {
        /// <summary>
        /// Warehouses are keyed by the warehouse id
        /// </summary>
        public string Key => WarehouseId;

        // format WNN, e.g., warehouse 1's ID: W01
        public string WarehouseId { get; set; }
    }

}
