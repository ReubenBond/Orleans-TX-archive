using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations
{
    [Serializable]
    public class OrderStatus : IComposedOperation<bool>
    {
        /// <summary>
        /// Specifies that we require this transfer to be atomic.
        /// </summary>
        public bool IsTransactional => true;

        public async Task<bool> Execute(IContext context)
        {
  //          		○ Initial data generation, by the client(sec 2.6.1)

  //          i.W_ID(warehouse) is a constant per client(there is no need to perform a read to get it)
		//	ii.D_ID(district) is generated uniformly at random from 1 to 10

  //          iii.C_ID(customer) is taken 60 % of the times by C_LASTNAME, the rest by C_ID.
		
		//○ Transaction execution(sec 2.6.2)
		//	i. // ONLY If Client selected by last Name

  //              1) C_ID = clients[N], where clients = get_by_lastname_simple(C_LAST) // C_LAST generated and N is the number of clients IDs retrieved by this method.

  //          ii.CustomerInfo = Customer(C_ID).get_info(C_ID)

  //          iii.latestOID = Customer(C_ID).getLatestOrderId()  // difference from spec:, where this is done by performing a query to the order table, and retrieving the latest (by date) order where the C_ID, D_ID and W_ID match. In this proposal we add a field to the customer entity called LATEST_O_ID, which helps us retrieve this order.
  //          //Further optimization:  group i-iii in a single call to a customer grain method.
  //          iv.Order(latestOID).getOrderLineInfo()

  //          v.formatNicely()

            return true;
        }
    }
}