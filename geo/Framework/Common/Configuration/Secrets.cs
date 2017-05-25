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

        public const string UsWestClusterStorage = "DefaultEndpointsProtocol=https;AccountName=orleanstpcwuswest;AccountKey=l03HqxRuWbtbxFr85d5Tx+uOjxf8vpHRt5IVe80UKmZnHS5kdQrSMmElzSyb/Ue6S2uFi4Z886Txg4GGm500pA==";
        public const string UsEastClusterStorage = "DefaultEndpointsProtocol=https;AccountName=orleanstpcwuseast;AccountKey=dqH9svsdQRX81/BgHyS6Z+8evN1QtWtDn1W+ROMDJZvUKI4lmC9HTR0XYY7Bt2bcbB4aEQr3B3GBqUFDtaCTPQ==";
        public const string UsCentralClusterStorage = "DefaultEndpointsProtocol=https;AccountName=orleanstpcwuscen;AccountKey=tLOwOWHZ+3zmA1LmNnQ+1hZ4xiJaaB0TIGm49Ze7IA/rpyicikVnad7y4l/27KNjsiMpOu8fPO4/g6qgKz92xQ==";
        public const string EuropeWestClusterStorage = "DefaultEndpointsProtocol=https;AccountName=orleanstpcweuropewest;AccountKey=hpAE4tuN9ceseoFEplnqe+cbRUSUECBeZoWM6cXozTZddKg6WsGv6R7GBfWlVfFuJv45cJGtu+oVJ1aY1qOnCg==";

        // conductors

        public const string UsWestConductor = "orleanstpcwconductor.cloudapp.net";
        public const string UsWestConductorStorage = "DefaultEndpointsProtocol=https;AccountName=orleanstpcwconductor;AccountKey=TdoW3jNPQiyLDRXvBdYQFG64BnJmAM4EJv7z4p4ZAbjqkS6JEeEJyniDRkFthW5of9ziebcK5aHoAxEGUORN+A==";

        public const string UsCenConductor = "orleanstpcwconductor2.cloudapp.net";
        public const string UsCenConductorStorage = "DefaultEndpointsProtocol=https;AccountName=orleanstpcwconductor2;AccountKey=Pfv7RJmvQVzEOAdQZqAG2KNK3WpSdo5e3iQU7MH7PJzL5FEqcQGUvgLqk5FVbo4Pgw8gY9zPKS78PBah3tZ2jg==";

        public const string UsEastConductor = "orleanstpcwconductor1.cloudapp.net";
        public const string UsEastConductorStorage = "DefaultEndpointsProtocol=https;AccountName=orleanstpcwconductor1;AccountKey=V4CQuBv4dtfJAJCs/75JplrAUZK98BtuGu3x6ElgvU+CFbgbG3p8VPDKm5BzHwt/6Cxu+00Bq4PRWURaylMz/w==";

        // results

        public const string ResultsStorage = "DefaultEndpointsProtocol=https;AccountName=orleansgeoresults;AccountKey=V241ZtUIfXXHVo5qBLzts45mIUDBnRG/WShvAzUKaUhBxrn+K0rgpvNOWmHvJ+wxUTHX5zqTfoQTHjsCloKMHA==";

    }
}
