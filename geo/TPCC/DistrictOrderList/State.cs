using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using Orleans.Concurrency;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations.DistrictOrderList
{
    /// <summary>
    /// The order list keeps the latest 20 orders of a district, used by the stock level transaction.
    /// </summary>
    [Serializable]
    public class OrderListState : Queue<string>
    {
    }

    /// <summary>
    /// Base class for all operations targeting order lists.
    /// </summary>
    [Serializable, Immutable]
    public abstract class DistrictOrderListOperation : IStorageOperation<OrderListState>
    {
        /// <summary>
        /// Districts are keyed by the district order list id
        /// </summary>
        public string Key => DistrictOrderListId;

        /// <summary>
        /// format: WNN-DN-OL, 
        /// example: W00-D0-OL is district 1's orders list in warehouse1
        /// </summary>
        public string DistrictOrderListId { get; set; }

    }

   
}
