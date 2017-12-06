using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Orleans.Concurrency;
using System.Threading.Tasks;

namespace TPCC.Operations.District
{
    /// <summary>
    /// Information stored for each district.
    /// </summary>
    [Serializable]
    public class DistrictState
    {
        public double Tax { get; set; }
        public double YTD { get; set; }
        public int NextOrderId { get; set; }
        public List<string> Clients { get; set; }
        public String Name { get; set; }
        public String Street1 { get; set; }
        public String Street2 { get; set; }
        public String City { get; set; }
        public String State { get; set; }
        public String Zip { get; set; }
    }

    /// <summary>
    /// Base class for all operations targeting districts.
    /// </summary>
    [Serializable, Immutable]
    public abstract class DistrictOperation : IStorageOperation<DistrictState>
    {
        /// <summary>
        /// Districts are keyed by the district id
        /// </summary>
        public string Key => DistrictId;

        /// <summary>
        /// format WNN-DN,
        /// example: W00-D0 is district 1 from warehouse1
        /// </summary>
        public string DistrictId { get; set; }
    }

}
