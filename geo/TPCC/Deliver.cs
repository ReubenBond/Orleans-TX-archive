using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations
{
    [Serializable]
    public class Deliver : IComposedOperation<bool>
    {
        public Guid WarehouseId { get; set; }
        public Guid CarrierId { get; set; }
        public DateTime DeliveryTime { get; set; }

        /// <summary>
        /// Specifies that we require this transfer to be atomic.
        /// </summary>
        public bool IsTransactional => true;

        public async Task<bool> Execute(IContext context)
        {
 		//○ Deferred transaction execution(sec 2.7.2) - output written to file(see 2.7.2.2)

  //          i.For each W_ID in warehouses

  //              1) Districts = Warehouse(W_ID).getDistricts() // different from spec; where districts are stored in a table and can be retrieved by their W_ID

  //              2) For each D_ID in Districts
  //                  a) NewOrders = District(D_ID).get_and_remove_new_orders()  // the same difference applies for new orders stored at districts

  //                  b) For each O_ID in NewOrders   // same applies
  //                      i) Order(O_ID).processOrder(O_CARRIER_ID, OL_DELIVERY_D)

  //                      ii) Customer(C_ID).orderWasDelivered(amount)

            return true;
        }
    }
}