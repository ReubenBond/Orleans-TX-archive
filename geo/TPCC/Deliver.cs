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
        public Guid Warehouse;
        public Guid Carrier;
        public DateTime DeliveryTime;

        /// <summary>
        /// Specifies that we require this transfer to be atomic.
        /// </summary>
        public bool IsTransactional => true;

        public async Task<bool> Execute(IContext context)
        {
  //          		○ Initial data generation, by the client(sec 2.7.1)

  //          i.W_ID(warehouse) is a constant per client(there is no need to perform a read to get it)
		//	ii.O_CARRIER_ID randomly selected from 1 - 10

  //          iii.OL_DELIVERY_D taken from the date time of the client.
		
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