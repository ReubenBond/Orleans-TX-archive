using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GeoBenchmarks.Common;
using Microsoft.WindowsAzure.Storage;
using Microsoft.WindowsAzure.Storage.Table;
using System.Diagnostics;
using System.IO;

namespace TraceDownloader
{
    /// <summary>
    /// A utility console application that downloads Orleans trace messages from 
    /// the Azure WADLogsTable into a single file in a local directory.
    /// </summary>
    public class Program
    {

        public class MyEntity : TableEntity
        {
            public string RoleInstance { get; set; }
            public string Message { get; set;}
        }

        static void Main(string[] args)
        {
            RunAsync().Wait();
        }

        public static async Task RunAsync()
        {

            // edit these lines to select the desired storage account and deployment id
            var connectionstring = "UseDevelopmentStorage=true";
            var deploymentid = "deployment28(2046)";

            // if you need to change the name of the output file, edit this line
            var destination = "C:\\home\\data\\temp\\trace";
            StreamWriter sw = new StreamWriter(destination);

            var storageAccount = CloudStorageAccount.Parse(connectionstring);
            var tableClient = storageAccount.CreateCloudTableClient();
            var table = tableClient.GetTableReference("WADLogsTable");

            TableQuery<MyEntity> tableQuery = new TableQuery<MyEntity>()
                .Where(TableQuery.CombineFilters(
                  TableQuery.GenerateFilterCondition("RowKey", QueryComparisons.LessThan, deploymentid + "___P"),
                  TableOperators.And,
                  TableQuery.GenerateFilterCondition("RowKey", QueryComparisons.GreaterThan, deploymentid + "___N")
                  ));

            int linecounter = 0;

            TableContinuationToken continuationToken = null;

            Console.WriteLine("connectionstring={0}", connectionstring);
            Console.WriteLine("deploymentid={0}", deploymentid);
            Console.WriteLine("destination={0}", destination);


            do
            {
                // Retrieve a segment (up to 1,000 entities).
                TableQuerySegment<MyEntity> tableQueryResult =
                    await table.ExecuteQuerySegmentedAsync(tableQuery, continuationToken);

                // Assign the new continuation token to tell the service where to
                // continue on the next iteration (or null if it has reached the end).
                continuationToken = tableQueryResult.ContinuationToken;

                // Print the number of rows retrieved.
                Console.WriteLine("retrieved {0} rows", tableQueryResult.Results.Count);

                foreach (var e in tableQueryResult.Results)
                {
                    //Console.WriteLine("{0} {1}", pair.Key,pair.Value);
                    linecounter++;

                    var trimmed = Trim(e.Message);

                    if (trimmed != null)
                        sw.WriteLine(trimmed);
                    else
                        Console.WriteLine("CANNOT PARSE: " + e.Message);

                    if (linecounter % 500 == 0)
                        Console.WriteLine("processed {0} lines", linecounter);
                }

                // Loop until a null continuation token is received, indicating the end of the table.
            } while (continuationToken != null);

            sw.Close();

        }

        public static string Trim(string message)
        {
            var startmarker = "Message=\"";
            var startpos = message.IndexOf(startmarker);

            if (startpos == -1)
                return null;
            else
                startpos = startpos + startmarker.Length;

            var endmarker1 = "\" TraceSource=\"WaWorkerHost.exe\"";
            var endpos = message.LastIndexOf(endmarker1);
            if (endpos != -1)
            {
                return message.Substring(startpos, endpos - startpos);
            }
           
            var endmarker2 = "\"";
            endpos = message.LastIndexOf(endmarker2);
            if (endpos != -1)
            {
                return message.Substring(startpos, endpos - startpos);
            }

            return null;
        }
    }
}
