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
        public string DistrictId { get; set; }

        public string Key => DistrictId;
    }
    
    [Serializable]
    public class DistrictState
    {
        public string DistrictId { get; set; }
        public double Tax { get; set; }
        public double YTD { get; set; }
        public int NextOrderId { get; set; }
        public List<string> Clients { get; set; }
        public List<string> NewOrders { get; set; }
        public String Name { get; set; }
        public String Street1 { get; set; }
        public String Street2 { get; set; }
        public String City { get; set; }
        public String State { get; set; }
        public String Zip { get; set; }
    }
}
