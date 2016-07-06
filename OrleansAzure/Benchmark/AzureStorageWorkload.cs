using GrainInterfaces;
using Microsoft.WindowsAzure.Storage;
using Microsoft.WindowsAzure.Storage.Table;
using Orleans;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Benchmark
{
    class AzureStorageWorkload : IWorkload
    {

        private OperationDescriptor[] operations;

        private CloudStorageAccount storageAccount; 
        private CloudTableClient azTableClient;
        private CloudTable table;

        private int partitionCount = 1;

        private long currentPK = 0;

        public AzureStorageWorkload(int partitionCount)
        {
            operations = new OperationDescriptor[1];

            operations[0] = new OperationDescriptor() { Name = "azure", FrequencyPercent = 100, Operation = op };
            this.partitionCount = partitionCount;
        }

        public void Initialize()
        {
            storageAccount = CloudStorageAccount.Parse("DefaultEndpointsProtocol=https;AccountName=tamerorleans;AccountKey=pqGGNPJOqaOg+1M995KfiCmjY6sDUSzVZkrBBiItufcDOUOByigl8EvYl4z3ZjyQVUhnPRfdI1c/PQ8EQsPgHQ==;");
            azTableClient = storageAccount.CreateCloudTableClient();
            table = azTableClient.GetTableReference("PerfTestTable");

            table.CreateIfNotExists();
        }

        public Task Warmup()
        {
            return TaskDone.Done;
        }

        public List<OperationDescriptor> GetOperations()
        {
            return new List<OperationDescriptor>(operations);
        }

        private async Task op()
        {
            long partition = Interlocked.Increment(ref currentPK) % partitionCount;
            string pk = partition.ToString();
            string rk = "0";

            var tr = new TestRow(pk, rk);
            tr.Name = "aaaaaaaaa";
            tr.Payload = new byte[1024];


            await table.ExecuteAsync(TableOperation.InsertOrReplace(tr));
        }

        private class TestRow : TableEntity
        {
            public TestRow(string pk, string rk)
            {
                this.PartitionKey = pk; // all entities are in the same partition for atomic read/writes
                this.RowKey = rk;
            }

            public TestRow()
            {
            }

            public string Name { get; set; }

            public byte[] Payload { get; set; }
        }
    }
}
