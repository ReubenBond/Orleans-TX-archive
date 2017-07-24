using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations.Warehouse
{
    /// <summary>
    /// Base class for all operations targeting warehouses.
    /// </summary>
    [Serializable]
    public abstract class WarehouseOperation : IStorageOperation<WarehouseState>
    {
        public Guid WarehouseId;

        public string Key => WarehouseId.ToString();
    }

    [Serializable]
    public class WarehouseState
    {
        public Guid WarehouseId;
        public double Tax;
        public double YTD;
        public String Street1;
        public String Street2;
        public String City;
        public String Zip;
    }
}
