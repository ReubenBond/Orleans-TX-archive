using GeoBenchmarks.Common;
using Microsoft.WindowsAzure.Storage;
using Microsoft.WindowsAzure.Storage.Blob;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GeoBenchmarks.Common
{
    public static class TestResultStorage
    {

        private static string TEST_CONTAINER = "tests";
        private static string RESULTFILE_CONTAINER = "results";

        public static string MakeTestName(string benchmarkname)
        {
            return string.Format("{1}-{0:o}", DateTime.UtcNow, benchmarkname);
        }

        public static async Task<CloudBlobDirectory> GetOrCreateTestDirectory(string testname, BlobRequestOptions options = null)
        {
            CloudStorageAccount account = Config.GetConductorStorage();
            CloudBlobClient blobclient = account.CreateCloudBlobClient();
            if (options != null)
            {
                blobclient.DefaultRequestOptions = options;
            }
            CloudBlobContainer container = blobclient.GetContainerReference(TEST_CONTAINER);
            await container.CreateIfNotExistsAsync();
            CloudBlobDirectory dir = container.GetDirectoryReference(testname);
            return dir;

        }

        public static async Task<CloudBlobDirectory> GetOrCreateResultFileDirectory(string testname)
        {
            CloudStorageAccount account = Config.GetResultsStorage();
            CloudBlobClient blobclient = account.CreateCloudBlobClient();
            CloudBlobContainer container = blobclient.GetContainerReference(RESULTFILE_CONTAINER);
            await container.CreateIfNotExistsAsync();
            CloudBlobDirectory dir = container.GetDirectoryReference(testname);
            return dir;
 
        }

        public static PowerQueryBuilder GetPowerQueryForResults(string testname)
        {
            var pq = new PowerQueryBuilder();

            var storageaccount = Config.GetResultsStorage().Credentials.AccountName;

            pq.Start("Blob Container", $"AzureStorage.Blobs(\"{storageaccount}\"){{[Name = \"{RESULTFILE_CONTAINER}\"]}}[Data]");
            pq.Transform("Json Result Files", "Table.SelectRows", "each Text.EndsWith([Name], \".json\")");
            pq.Transform("Extract Folder Name", "Table.AddColumn", "\"Folder\", each List.First(Text.Split([Name],\"/\"))");
            pq.Transform("Remove Boring Columns", "Table.RemoveColumns", "{\"Name\", \"Date accessed\", \"Date modified\", \"Date created\", \"Attributes\", \"Extension\", \"Folder Path\"}");
            pq.Transform("Filter By Folder", "Table.SelectRows", $"each ([Folder] = \"{testname}\")");
            pq.Transform("Parse JSON Files", "Table.TransformColumns", "{{\"Content\", Json.Document}}");         

            return pq;       
        }

    }
}
