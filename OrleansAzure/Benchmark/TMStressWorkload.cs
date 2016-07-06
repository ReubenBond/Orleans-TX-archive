using GrainInterfaces;
using Orleans;
using Orleans.Transactions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Benchmark
{
    class TMStressWorkload : IWorkload
    {

        private OperationDescriptor[] operations;

        private ITMProxyDirectoryGrain[] directories;
        long index = 0;

        public TMStressWorkload(int directory_count)
        {
            directories = new ITMProxyDirectoryGrain[directory_count];
            operations = new OperationDescriptor[1];
            operations[0] = new OperationDescriptor() { Name = "TA", FrequencyPercent = 100, Operation = StartCommit };
        }

        public void Initialize()
        {
            GrainClient.Initialize();
            for (int i = 0; i < directories.Length; i++)
            {
                directories[i] = GrainClient.GrainFactory.GetGrain<ITMProxyDirectoryGrain>(i);
            }
        }

        public Task Warmup()
        {
            return TaskDone.Done;
        }

        public List<OperationDescriptor> GetOperations()
        {
            return new List<OperationDescriptor>(operations);
        }

        private async Task StartCommit() {
            var startTime = DateTime.Now;
            var directory = directories[Interlocked.Increment(ref index) % directories.Length];
            var proxy = await directory.GetReference();

            for (int round = 0; round < 2; round++)
            {
                var timeouts = new List<TimeSpan>();
                for (int i = 0; i < 500; i++)
                {
                    timeouts.Add(TimeSpan.FromSeconds(10));
                }

                var response = await proxy.StartTransactions(timeouts);
                var transactions = new List<TransactionInfo>();
                for (int i = 0; i < response.TransactionId.Count; i++)
                {
                    var id = response.TransactionId[i];
                    var ti = new TransactionInfo(id);
                    for (int j = Math.Max(0, i - 2); j < i; j++)
                    {
                        ti.DependentTransactions.Add(response.TransactionId[j]);
                    }
                    transactions.Add(ti);
                }
                await proxy.CommitTransactions(transactions);
            }

        }
    }
}
