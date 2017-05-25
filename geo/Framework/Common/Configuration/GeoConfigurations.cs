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

        public string GetResultsStorage()
        {
            return Secrets.ResultsStorage;
        }


        public Guid GetServiceId()
        {
            return new Guid("c14a1fac-d305-42f8-9bce-81a7d38da9c7");
        }
    }

    /// <summary>
    /// Configuration for a single cluster in (useast) with conductor in (useast)
    /// </summary>
    public class UsEast : IGeoConfiguration
    {
        public IEnumerable<KeyValuePair<string, string>> GetClusters()
        {
            yield return new KeyValuePair<string, string>("useast", Secrets.UsEastClusterStorage);
        }

        public string GetConductorEndpoint()
        {
            return Secrets.UsEastConductor;
        }

        public string GetConductorStorage()
        {
            return Secrets.UsEastConductorStorage;
        }

        public string GetResultsStorage()
        {
            return Secrets.ResultsStorage;
        }

        public Guid GetServiceId()
        {
            return new Guid("33d1b937-18ed-4e1c-9d2e-ed37a8b5a463");
        }
    }

    /// <summary>
    /// Configuration for a single cluster in (uscentral) with conductor in (uscentral)
    /// </summary>
    public class UsCentral : IGeoConfiguration
    {
        public IEnumerable<KeyValuePair<string, string>> GetClusters()
        {
            yield return new KeyValuePair<string, string>("uscen", Secrets.UsCentralClusterStorage);
        }

        public string GetConductorEndpoint()
        {
            return Secrets.UsCenConductor;
        }

        public string GetConductorStorage()
        {
            return Secrets.UsCenConductorStorage;
        }
        public string GetResultsStorage()
        {
            return Secrets.ResultsStorage;
        }

        public Guid GetServiceId()
        {
            return new Guid("16dcb6b0-26e3-4135-bfc5-9f1739ef8416");
        }
    }

    /// <summary>
    /// Configuration for a single cluster in (uswest) with conductor in (uswest)
    /// </summary>
    public class UsWest : IGeoConfiguration
    {
        public IEnumerable<KeyValuePair<string, string>> GetClusters()
        {
            yield return new KeyValuePair<string, string>("uswest", Secrets.UsWestClusterStorage);
        }

        public string GetConductorEndpoint()
        {
            return Secrets.UsWestConductor;
        }

        public string GetConductorStorage()
        {
            return Secrets.UsWestConductorStorage;
        }

        public string GetResultsStorage()
        {
            return Secrets.ResultsStorage;
        }

        public Guid GetServiceId()
        {
            return new Guid("6fc6da81-6db4-41fa-9163-aaa96f49e2df");
        }
    }

    /// <summary>
    /// Configuration for two clusters in (uswest and europewest) with a conductor in (uswest)
    /// </summary>
    public class UsWestAndEuropeWest : IGeoConfiguration
    {
        public IEnumerable<KeyValuePair<string, string>> GetClusters()
        {
            yield return new KeyValuePair<string, string>("uswest", Secrets.UsWestClusterStorage);
            yield return new KeyValuePair<string, string>("europewest", Secrets.EuropeWestClusterStorage);
        }

        public string GetConductorEndpoint()
        {
            return Secrets.UsWestConductor;
        }

        public string GetConductorStorage()
        {
            return Secrets.UsWestConductorStorage;
        }

        public string GetResultsStorage()
        {
            return Secrets.ResultsStorage;
        }

        public Guid GetServiceId()
        {
            return new Guid("87cac6d8-ff8a-4875-8386-4d2088183b29");
        }
    }


    /// <summary>
    /// Configuration for two clusters in (uswest and useast) with a conductor in (uswest)
    /// </summary>
    public class UsWestAndUsEast : IGeoConfiguration
    {
        public IEnumerable<KeyValuePair<string, string>> GetClusters()
        {
            yield return new KeyValuePair<string, string>("uswest", Secrets.UsWestClusterStorage);
            yield return new KeyValuePair<string, string>("useast", Secrets.UsEastClusterStorage);
        }

        public string GetConductorEndpoint()
        {
            return Secrets.UsWestConductor;
        }

        public string GetConductorStorage()
        {
            return Secrets.UsWestConductorStorage;
        }

        public string GetResultsStorage()
        {
            return Secrets.ResultsStorage;
        }

        public Guid GetServiceId()
        {
            return new Guid("56d89c53-ee05-425b-9358-d1315d40a254");
        }
    }


    /// <summary>
    /// Configuration for three clusters in (uswest, useast and europewest) with a conductor in (useast)
    /// </summary>
    public class TwoUsOneEurope : IGeoConfiguration
    {
        public IEnumerable<KeyValuePair<string, string>> GetClusters()
        {
            yield return new KeyValuePair<string, string>("uswest", Secrets.UsWestClusterStorage);
            yield return new KeyValuePair<string, string>("useast", Secrets.UsEastClusterStorage);
            yield return new KeyValuePair<string, string>("europewest", Secrets.EuropeWestClusterStorage);
        }

        public string GetConductorEndpoint()
        {
            return Secrets.UsEastConductor;
        }

        public string GetConductorStorage()
        {
            return Secrets.UsEastConductorStorage;
        }

        public string GetResultsStorage()
        {
            return Secrets.ResultsStorage;
        }

        public Guid GetServiceId()
        {
            return new Guid("0b0f924b-5b94-4e52-865c-5146c04e877e");
        }
    }
}
