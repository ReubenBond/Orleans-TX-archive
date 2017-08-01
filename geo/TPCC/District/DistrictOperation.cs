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
//  get_and_remove_new_orders

namespace TPCC.Operations.District
{
    [Serializable]
    public abstract class DistrictOperation : IStorageOperation<DistrictState>
    {
        /// <summary>
        /// GrainId and Tpc-c addressable ID
        /// Should be of the form: WNN-DN, example: W00-D0 is district 1 frin warehouse1
        /// </summary>
        //shoud we just use Key?
        public string DistrictId;

        public string Key => DistrictId;
    }
    
    [Serializable]
    public class DistrictState
    {
        public string DistrictId;
        public double Tax;
        public double YTD;
        //public int NextOrderId;
        //public List<string> Clients;
        public List<string> NewOrders;
        public String Name;
        public String Street1;
        public String Street2;
        public String City;
        public String State;
        public String Zip;
    }
}
