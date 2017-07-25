using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations.Order
{
    [Serializable]
    public abstract class OrderOperation : IStorageOperation<OrderState>
    {
        public Guid OrderId;

        public string Key => OrderId.ToString();
    }

    [Serializable]
    public class OrderState
    {
        public Guid OrderId;
        public Guid DistrictId;
        public Guid WarehouseId;
        public Guid CustomerId;
        public DateTime EntryDate;
        public Guid CarrierId;
        public bool AllLocal;
        public List<OrderLine> OrderLines;
    }
}
