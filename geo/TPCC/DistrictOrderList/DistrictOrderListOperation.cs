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
    /// this per-district list keeps the latest 20 orders of a district, used by the stock level transaction.
    /// </summary>
    [Serializable, Immutable]
    public abstract class DistrictOrderListOperation : IStorageOperation<OrderListState>
    {
        /// <summary>
        /// GrainId and Tpc-c addressable ID
        /// Should be of the form: WNN-DN-OL, example: W00-D0-OL is district 1's orders list in warehouse1
        /// </summary>
        public string DistrictOrderListId { get; set; }

        public string Key => DistrictOrderListId;
    }

    [Serializable]
    public class OrderListState
    {
        /// <summary>
        /// The list is implemented as a queue since we only keep the most recent entries.
        /// </summary>
        public Queue<string> OrderList { get; set; }
    }
}
