using Microsoft.WindowsAzure.Storage;
using Microsoft.WindowsAzure.Storage.Table;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace AzureTableBenchmark
{
    class Program
    {
        static long opsCount;
        static DateTime lastClearedTime;

        static DateTime startTime;
        static TimeSpan warmupPeriod;

        static Timer throughputTimer;

        static void Main(string[] args)
        {
            CloudStorageAccount storageAccount = CloudStorageAccount.Parse("");
            CloudTableClient azTableClient = storageAccount.CreateCloudTableClient();
            CloudTable table = azTableClient.GetTableReference("PerfTestTable");

            table.CreateIfNotExists();

            
        }
    }
}
