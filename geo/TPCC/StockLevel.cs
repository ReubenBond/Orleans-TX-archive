using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations
{
    [Serializable]
    public class StockLevel : IComposedOperation<bool>
    {
        /// <summary>
        /// Specifies that we require this transfer to be atomic.
        /// </summary>
        public bool IsTransactional => true;

        public async Task<bool> Execute(IContext context)
        {
  //          		○ Initial data generation, by the client(sec 2.7.1)

  //          i.W_ID(warehouse)and D_ID  are a constant per client(there is no need to perform a read to get it).The transaction is executed at only one district

  //          ii.THRESHOLD is defined randomly from 10 - 20
		//○ Transaction execution(sec 2.7.2)
		//	i.nextOID = District(D_ID).getNextOID()  // get the next order ID

  //          ii.For OID in (nextOID - 20, …, nextOID - 1) //assuming that orders are totally ordered and that this sequence has no gaps.
		//		1) itemList += Order(O_ID).getItemsWithLowStockLevel(THRESHOLD) // different from spec, itemList initially empty

  //              2) Return countDifferentItems(itemList)


            return true;
        }
    }
}