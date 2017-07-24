using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

// TODO: implement the following operation
//  get_by_lastname
//  get_order_info
//  add_new_order
//  new_payment
//  get_and_remove_new_orders

namespace TPCC.Operations.District
{
    /// <summary>
    /// Base class for all operations targeting districts.
    /// </summary>
    [Serializable]
    public abstract class DistrictOperation : IStorageOperation<DistrictState>
    {
        public Guid DistrictId;

        public string Key => DistrictId.ToString();
    }
    
    [Serializable]
    public class DistrictState
    {
        public Guid DistrictId;
        public double Tax;
        public double YTD;
        public int NextOrderId;
        public List<Guid> Clients;
        public List<Guid> NewOrders;
        public String Name;
        public String Street1;
        public String Street2;
        public String City;
        public String Zip;
    }
}
