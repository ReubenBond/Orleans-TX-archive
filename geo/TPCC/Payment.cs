using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations
{
    [Serializable]
    public class Payment : IComposedOperation<bool>
    {
        /// <summary>
        /// Specifies that we require this transfer to be atomic.
        /// </summary>
        public bool IsTransactional => true;

        public async Task<bool> Execute(IContext context)
        {

  //          		○ Initial data generation, by the client(sec 2.5.1)

  //          i.W_ID(warehouse) is a constant per client(there is no need to perform a read to get it)
		//	ii.D_ID(district) is generated uniformly at random from 1 to 10

  //          iii.C_ID(customer) is taken 60 % of the times by C_LASTNAME, the rest by C_ID.Independently of choosing customer by last name or ID, 15 % of the times payments are done to other warehouses, and D_ID and W_ID must be chosen accordingly.
  //         iv.H_AMOUNT payment amount is generated random from 1 to 5000

  //          v.H_DATE: payment date assigned by the client
			
		//○ Transaction execution(sec 2.5.2)
		//	i.W_INFO = W_NAME, W_STREET_1, W_STREET_2, W_CITY, W_STATE, W_ZIP = Warehouse(W_ID).newPayment(H_AMOUNT)

  //          ii.D_INFO = D_NAME, D_STREET_1, D_STREET_2, D_CITY, D_STATE, D_ZIP = District(D_ID).newPayment(H_AMOUNT)

  //          iii. // ONLY If Client selected by last Name

  //              1) C_ID = clients[N], where clients = District(D_ID).get_by_lastname(C_LAST) // C_LAST generated and N is the number of clients IDs retrieved by this method.

  //          iv.CustomerInfo = new_order(C_ID, H_AMOUNT)

  //          v.If C_CREDIT(withing clientInfo) == "BC" // bad client

  //              1) Customer(C_ID).updateData(H_AMMOUNT)
  //              // Difference from specification: the action of creating the updated data is done at the client, and in this case, this is done by the customer grain. 
  //          vi.H_DATA = W_NAME concat D_NAME

  //          vii.Customer(C_ID).updateHistory(C_ID, D_ID, W_ID, H_DATA)
		//	// Further Optimization:  iv to vi could be grouped in a single call to the customer grain


            return true;
        }
    }
}