using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Collections.Specialized;

namespace TPCC.Operations.Warehouse
{
    [Serializable]
    public abstract class WarehouseOperation : IStorageOperation<WarehouseState>
    {
        // This is the GrainId
        // respect the form WNN, e.g., warehouse 1's ID: W01
        public string WarehouseId;

        public string Key => WarehouseId;
    }

    [Serializable]
    public class WarehouseState
    {
        public string WarehouseId;
        public double Tax;
        public double YTD;
        public String Name;
        public String Street1;
        public String Street2;
        public String City;
        public String State;
        public String Zip;
    }
}
