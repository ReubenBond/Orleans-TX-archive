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
        public string WarehouseId { get; set; }
        public string DistrictId { get; set; }
        public string CustomerId { get; set; }
        public double Amount { get; set; }
        public DateTime PaymentDate { get; set; }

        /// <summary>
        /// Specifies that we require this transfer to be atomic.
        /// </summary>
        public bool IsTransactional => true;

        public async Task<bool> Execute(IContext context)
        {
            await context.Perform(new Warehouse.NewPayment()
            {
                WarehouseId = WarehouseId,
                Amount = Amount
            });

            await context.Perform(new District.NewPayment()
            {
                DistrictId = DistrictId,
                Amount = Amount
            });
           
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