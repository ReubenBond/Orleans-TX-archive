using Orleans;
using Orleans.Transactions;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Benchmark
{
    class TMValidationWorkload : IWorkload
    {
        private OperationDescriptor[] operations;
        private TransactionManager tm;
        int groupSize;
        bool reversed;

        public TMValidationWorkload(int group_size, bool reversed)
        {
            groupSize = group_size;
            this.reversed = reversed;
            tm = new TransactionManager(new TransactionsConfiguration()
            {
                TransactionIdAllocationBatchSize = 10000000,
                AvailableTransactionIdThreshold = 500000
            });
            operations = new OperationDescriptor[1];
            operations[0] = new OperationDescriptor() { Name = "Validation", FrequencyPercent = 100, Operation = StartCommit };
        }

        public void Initialize()
        {
            tm.Start();
        }

        public Task Warmup()
        {
            return TaskDone.Done;
        }

        public List<OperationDescriptor> GetOperations()
        {
            return new List<OperationDescriptor>(operations);
        }

        private async Task StartCommit()
        {
            List<Task> tasks = new List<Task>();
            List<TransactionInfo> transactions = new List<TransactionInfo>();
            for (int round = 0; round < 5000 / groupSize; round++)
            {
                List<long> ids = new List<long>(groupSize);
                for (int i = 0; i < groupSize; i++)
                {
                    ids.Add(tm.StartTransaction(TimeSpan.FromSeconds(30)));
                }

                List<TransactionInfo> group = new List<TransactionInfo>();
                for (int i = 0; i < groupSize; i++)
                {
                    TransactionInfo ti = new TransactionInfo(ids[i]);
                    for (int j = 0; j < i; j++)
                    {
                        ti.DependentTransactions.Add(ids[j]);
                    }
                    group.Add(ti);
                }

                if (reversed)
                {
                    group.Reverse();
                }

                transactions.AddRange(group);
            }

            foreach (var t in transactions)
            {
                tasks.Add(tm.CommitTransaction(t));
            }

            await Task.WhenAll(tasks);
        }

    }
}
