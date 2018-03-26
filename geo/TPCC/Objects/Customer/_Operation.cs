using Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Orleans.Concurrency;

namespace TPCC.Operations.Customer
{
    /// <summary>
    /// Base class for all operations targeting customers.
    /// </summary>
    [Serializable, Immutable]
    public abstract class CustomerOperation : StorageOperation<CustomerState>
    {
        /// <summary>
        /// Customer states are keyed by a customer id that is globally unique
        /// </summary>
        public override string Key => CustomerId;

        /// <summary>
        /// format WNN-DN-CNNNN (max of 3k customers per district), 
        /// example: W00-D0-C2500 is customer 2501 from district 1 and warehouse1
        /// </summary>
        public string CustomerId { get; set; }

    }


}
