using Operations;
using System;
using System.Collections.Generic;
using Orleans.Concurrency;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations.DistrictOrderList
{
    /// <summary>
    /// Base class for all operations targeting order lists.
    /// </summary>
    [Serializable, Immutable]
    public abstract class DistrictOrderListOperation : StorageOperation<OrderListState>
    {
        /// <summary>
        /// Districts are keyed by the district order list id
        /// </summary>
        public override string Key => DistrictOrderListId;

        /// <summary>
        /// format: WNN-DN-OL, 
        /// example: W00-D0-OL is district 1's orders list in warehouse1
        /// </summary>
        public string DistrictOrderListId { get; set; }

    }

   
}
