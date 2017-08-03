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
        public string WarehouseId { get; set; }
        public string DistrictId { get; set; }
        public int Threshold { get; set; }

        /// <summary>
        /// Specifies that we require this transfer to be atomic.
        /// </summary>
        public bool IsTransactional => true;

        public async Task<bool> Execute(IContext context)
        {
            //	i.nextOID = District(D_ID).getNextOID()  // get the next order ID
            //var nextOrderId = await context.Perform(new District.GetAndIncrementNewOrderId()
            //{
            //    DistrictId = DistrictId
            //});

  //          ii.For OID in (nextOID - 20, …, nextOID - 1) //assuming that orders are totally ordered and that this sequence has no gaps.
		//		1) itemList += Order(O_ID).getItemsWithLowStockLevel(THRESHOLD) // different from spec, itemList initially empty

  //              2) Return countDifferentItems(itemList)
  
            return true;
        }
    }
}