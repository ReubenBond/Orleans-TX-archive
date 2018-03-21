using Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Orleans.Concurrency;


namespace TPCC.Operations.DistrictNewOrderQueue
{
    /// <summary>
    /// The new-order queue keeps new, unprocessed orders of a district, used by the delivery transaction.
    /// </summary>
    [Serializable]
    public class DistrictNewOrderQueueState
    {
        public Queue<string> NewOrderQueue { get; set; }
    }

}
