using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations.Order
{
    /// <summary>
    /// Base class for all operations targeting orders.
    /// </summary>
    [Serializable]
    public abstract class OrderOperation : IStorageOperation<OrderState>
    {
        public Guid OrderId;

        public string Key => OrderId.ToString();
    }

    [Serializable]
    public class OrderState
    {
        public Guid DistrictId;
        public double Tax;
        public Guid NextOrderId;
        public List<Guid> Clients;
        public List<Guid> NewOrders;
        public String Name;
        public String Street1;
        public String Street2;
        public String City;
        public String Zip;
    }
}
