using Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Orleans.Concurrency;
using System.Threading.Tasks;

namespace TPCC.Operations.District
{

    /// <summary>
    /// Base class for all operations targeting districts.
    /// </summary>
    [Serializable, Immutable]
    public abstract class DistrictOperation : StorageOperation<DistrictState>
    {
        /// <summary>
        /// Districts are keyed by the district id
        /// </summary>
        public override string Key => DistrictId;

        /// <summary>
        /// format WNN-DN,
        /// example: W00-D0 is district 1 from warehouse1
        /// </summary>
        public string DistrictId { get; set; }
    }

}
