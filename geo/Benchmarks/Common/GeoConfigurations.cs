using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GeoBenchmarks.Common.GeoConfigurations
{

    /// <summary>
    /// Configuration for local simulation
    /// </summary>
    public class LocalSimulation : IGeoConfiguration
    {
        public IEnumerable<KeyValuePair<string, string>> GetClusters()
        {
            // is a single cluster configuration
            yield return new KeyValuePair<string, string>("main", "UseDevelopmentStorage=true");
        }

        public string GetConductorEndpoint()
        {
            return "localhost:20474"; // matches Conductor.WebRole properties
        }

        public string GetConductorStorage()
        {
            return "UseDevelopmentStorage=true";
        }

        public Guid GetServiceId()
        {
            return new Guid("c14a1fac-d305-42f8-9bce-81a7d38da9c7");
        }
    }

    /// <summary>
    /// Configuration for a single cluster in (useast) with conductor in (useast)
    /// Entries in [brackets] to be filled in with concrete names and keys
    /// </summary>
    public class UsEast : IGeoConfiguration
    {
        public IEnumerable<KeyValuePair<string, string>> GetClusters()
        {
            yield return new KeyValuePair<string, string>("useast", "DefaultEndpointsProtocol=https;AccountName=[useaststorage];AccountKey=[...]");
        }

        public string GetConductorEndpoint()
        {
            return "[myuseastconductor].cloudapp.net";
        }

        public string GetConductorStorage()
        {
            return "DefaultEndpointsProtocol=https;AccountName=[myuseastconductorstorage];AccountKey=[...]";
        }

        public Guid GetServiceId()
        {
            return new Guid("33d1b937-18ed-4e1c-9d2e-ed37a8b5a463");
        }
    }

    /// <summary>
    /// Configuration for two clusters in (uswest and europewest) with a conductor in (uswest)
    /// Entries in [brackets] to be filled in with concrete names and keys
    /// </summary>
    public class UsWestAndEuropeWest : IGeoConfiguration
    {
        public IEnumerable<KeyValuePair<string, string>> GetClusters()
        {
            yield return new KeyValuePair<string, string>("uswest", "DefaultEndpointsProtocol=https;AccountName=[usweststorage];AccountKey=[...]");
            yield return new KeyValuePair<string, string>("europewest", "DefaultEndpointsProtocol=https;AccountName=[europeweststorage];AccountKey=[...]");
        }

        public string GetConductorEndpoint()
        {
            return "[myuswestconductor].cloudapp.net";
        }

        public string GetConductorStorage()
        {
            return "DefaultEndpointsProtocol=https;AccountName=[myuswestconductorstorage];AccountKey=[...]";
        }

        public Guid GetServiceId()
        {
            return new Guid("87cac6d8-ff8a-4875-8386-4d2088183b29");
        }
    }
}
