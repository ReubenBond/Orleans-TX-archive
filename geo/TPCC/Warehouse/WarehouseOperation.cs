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
    [Serializable, Immutable]
    public abstract class WarehouseOperation : IStorageOperation<WarehouseState>
    {
        // This is the GrainId
        // respect the form WNN, e.g., warehouse 1's ID: W01
        public string WarehouseId { get; set; }

        public string Key => WarehouseId;
    }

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
}
