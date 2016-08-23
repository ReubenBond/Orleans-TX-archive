using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GeoBenchmarks.Common
{
    internal class Secrets
    {
        // fill in the missing information before deploying

        // storage accounts for each cluster

        public const string UsWestClusterStorage = "DefaultEndpointsProtocol=https;AccountName=[*];AccountKey=[...]";
        public const string UsEastClusterStorage = "DefaultEndpointsProtocol=https;AccountName=[*];AccountKey=[...]";
        public const string EuropeWestClusterStorage = "DefaultEndpointsProtocol=https;AccountName=[*];AccountKey=[...]";

        // conductors

        public const string UsWestConductor = "[*].cloudapp.net";
        public const string UsWestConductorStorage = "DefaultEndpointsProtocol=https;AccountName=[*];AccountKey=[...]";

        public const string UsEastConductor = "[*].cloudapp.net";
        public const string UsEastConductorStorage = "DefaultEndpointsProtocol=https;AccountName=[*];AccountKey=[...]";

    }
}
