
using System;
using System.Collections.Generic;
using System.Linq;

namespace GeoBenchmarks.Common
{
    public interface IGeoConfiguration
    {
        /// <summary>
        /// The service id. Must be the same for all clusters.
        /// </summary>
        /// <returns></returns>
        Guid GetServiceId();

        /// <summary>
        /// The endpoint on which the conductor is listening for loadgenerators.
        /// </summary>
        /// <returns></returns>
        string GetConductorEndpoint();

        /// <summary>
        /// The storage account used by the conductor for trace files, validation, etc.
        /// </summary>
        /// <returns></returns>
        string GetConductorStorage();

        /// <summary>
        /// The storage account used for storing result json files
        /// </summary>
        /// <returns></returns>
        string GetResultsStorage();


        /// <summary>
        /// A list of clusters; each is a pair of string containing (1) the cluster id, 
        /// and (2) the connection string for the storage account used by this cluster.
        /// </summary>
        /// <returns></returns>
        IEnumerable<KeyValuePair<string, string>> GetClusters();

    }

}