using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations
{
    [Serializable]
    public class Parameters
    {

        #region Scaling

        /// <summary>
        /// Number of Warehouses
        /// </summary>
        public int NumberOfWarehouses { get; set; }

        /// <summary>
        /// Number of Districts
        /// </summary>
        public int NumberOfDistricts { get; set; }

        /// <summary>
        /// Number of customers per district
        /// </summary>
        public int CustomersPerDistrict { get; set; }

        /// <summary>
        /// Number of Items
        /// </summary>
        public int NumberOfItems { get; set; }

        #endregion


        #region Partitioning

        /// <summary>
        /// number of partitions for items
        /// </summary>
        public int Segments { get; set; }

        /// <summary>
        /// selects partitioning scheme
        /// </summary>
        [JsonConverter(typeof(StringEnumConverter))]
        public PartitionMode Partitioning { get; set; }


        #endregion



        #region Configuration

        /// <summary>
        /// Use Random (true) or NuRand (false) function.
        /// </summary>
        public bool IsDebugTest { get; set; }

        /// <summary>
        /// If true, transactions access all grains in a total order
        /// </summary>
        public bool AvoidDeadlocks { get; set; }

        /// <summary>
        /// How many warehouses to create per init operation
        /// </summary>
        public int InitLength { get; set; } = 1;

        /// <summary>
        /// Max of concurrent operations during initialization
        /// </summary>
        public int InitParallelism { get; set; } = 10;

        /// <summary>
        /// the random seed for this run
        /// </summary>
        public int RandomSeed { get; set; }


        #endregion

    }
}