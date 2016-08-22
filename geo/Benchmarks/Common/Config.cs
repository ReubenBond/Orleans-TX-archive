using Microsoft.Azure;
using Microsoft.WindowsAzure.Storage;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GeoBenchmarks.Common
{
    public static class Config
    {


        private static Lazy<IGeoConfiguration> configuration = new Lazy<IGeoConfiguration>(() =>
        {
            //var typename = CloudConfigurationManager.GetSetting("GeoConfiguration");
            var typename = "GeoBenchmarks.Common.LocalSimulation";
            return (IGeoConfiguration)Activator.CreateInstance("GeoBenchmarks.Common", typename);
        });

        private static Lazy<string> clusterid = new Lazy<string>(() =>
        {
            return CloudConfigurationManager.GetSetting("DataCenter");
        });

        public static IGeoConfiguration GetConfiguration()
        {
            return configuration.Value;
        }

        public static string GetConductor()
        {
            return configuration.Value.GetConductorEndpoint();
        }

        public static string GetClusterId()
        {
            return clusterid.Value;
        }

        public static string GetMultiCluster()
        {
            return string.Join(",", configuration.Value.GetClusters().Select(kvp => kvp.Key));
        }

        public static bool InCloud()
        {
            return !(configuration.Value is LocalSimulation);
        }

        /// <summary>
        /// Returns Storage account associated with benchmark data
        /// such as statistics, results, validation
        /// </summary>
        /// <returns></returns>
        public static CloudStorageAccount GetConductorStorage()
        {
            return CloudStorageAccount.Parse(configuration.Value.GetConductorStorage());
        }


        public static string GetConductorStorageConnectionString()
        {
            return configuration.Value.GetConductorStorage();
        }

        /// <summary>
        /// Returns Storage account for datacenter-local storage
        /// </summary>
        /// <returns></returns>
        public static CloudStorageAccount GetLocalStorage()
        {
            return CloudStorageAccount.Parse(GetLocalStorageConnectionString());
        }

        /// <summary>
        /// Returns Storage account for datacenter-local storage
        /// </summary>
        /// <returns></returns>
        public static string GetLocalStorageConnectionString()
        {
            foreach (var cluster in configuration.Value.GetClusters())
                if (cluster.Key == clusterid.Value)
                    return cluster.Value;

            throw new Exception(string.Format("no storage account for cluster {0}", clusterid.Value));
        }

        public static string Print()
        {
            StringBuilder b = new StringBuilder();
            b.Append(" clusterid=");
            b.Append(clusterid.Value);
            var conf = configuration.Value;
            b.Append(" service=");
            b.Append(configuration.Value.GetServiceId());
            b.Append(" conductor=");
            b.Append(conf.GetConductorEndpoint());
            b.Append(" conductorstorage=");
            var a = CloudStorageAccount.Parse(conf.GetConductorStorage());
            b.Append(a.ToString());
            b.Append(" clusters:");
            foreach (var kvp in conf.GetClusters())
            {
                b.Append(' ');
                b.Append(kvp.Key);
                b.Append('=');
                var account = CloudStorageAccount.Parse(kvp.Value);
                b.Append(account.ToString());
            }
            return b.ToString();
        }
    }
}
