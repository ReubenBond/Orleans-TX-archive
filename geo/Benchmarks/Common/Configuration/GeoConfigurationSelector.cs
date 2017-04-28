using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GeoBenchmarks.Common
{
    /// <summary>
    ///  This class defines a mapping from configuration names to IGeoConfiguration objects.
    /// </summary>
    public static class GeoConfigurationSelector
    {
        public static IGeoConfiguration Lookup(string confname)
        {
            switch(confname)
            {
                case "LocalSimulation":
                    return new GeoConfigurations.LocalSimulation();

                case "UsWest":
                    return new GeoConfigurations.UsWest();

                case "UsCen":
                    return new GeoConfigurations.UsCentral();

                case "UsEast":
                    return new GeoConfigurations.UsEast();

                case "UsWestAndEuropeWest":
                    return new GeoConfigurations.UsWestAndEuropeWest();

                case "UsWestAndUsEast":
                    return new GeoConfigurations.UsWestAndUsEast();

                case "TwoUsOneEurope":
                    return new GeoConfigurations.TwoUsOneEurope();

                default:
                    throw new Exception(string.Format("unknown name {0} for geo-configuration", confname));
            }
        }
    }
}
