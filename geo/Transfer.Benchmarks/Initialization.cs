using GeoBenchmarks.Common;
using Orleans;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Transfer.Operations.Account;
using Operations;
using System.Diagnostics;
using Transfer.Operations;

namespace Transfer.Benchmarks
{
    public static class Initialization
    {
        /// <summary>
        /// Get the list of accounts
        /// </summary>
        public static Guid[] GetAccountList(BaseParameters parameters)
        {
            var accounts = new Guid[parameters.Accounts];

            // by using the same random seed, we ensure the same list of accounts is used by everyone
            var deterministicRandom = new Random(parameters.RandomSeed);

            var randomBytes = new byte[16];
            for (int i = 0; i < parameters.Accounts; i++)
            {
                deterministicRandom.NextBytes(randomBytes);
                accounts[i] = new Guid(randomBytes);
            }

            return accounts;
        }

        public static List<Guid> GetAccountPartition(Guid[] accounts, int numPartitions, int partition)
        {
            var list = new List<Guid>();
            for (int i = partition; i < accounts.Length; i += numPartitions)
            {
                list.Add(accounts[i]);
            }
            return list;
        }

        /// <summary>
        /// Deposit money to a partition of the accounts
        /// </summary>
        /// <param name="accounts">the accounts</param>
        /// <param name="numPartitions">the total number of partitions</param>
        /// <param name="myIndex">the partition to initialize</param>
        /// <param name="maxConcurrency">the maximum concurrency for issuing requests</param>
        /// <param name="initialBalance">the initial balance to deposit</param>
        /// <returns></returns>
        public static async Task DepositInitialMoney(BaseParameters parameters, Guid[] accounts, int numPartitions, int myIndex, int maxConcurrency, int initialBalance, Action<string> trace)
        {
            trace($"Initial balance being set to {initialBalance} starting at account {myIndex} to {numPartitions}");
            trace($"Accounts Length: {accounts.Length}");

            var operationsContext = OperationsClient.GetContext(parameters.Implementation);

            if (parameters.NumAccountBuckets > 0)
            {
                operationsContext.PartitionOracle = new Bucketer()
                {
                    NumBuckets = parameters.NumAccountBuckets
                };
            }

            var initTasks = new ThrottledTaskList<Task>(maxConcurrency);

            int initialized = 0;

            var stopwatch = new Stopwatch();

            for (int i = myIndex; i < accounts.Length; i += numPartitions)
            {
                var initialDepositOp = new SetBalance() {
                    AccountNumber = accounts[i],
                    NewBalance = initialBalance
                };
                await initTasks.AddAsync(operationsContext.Perform(initialDepositOp));

                if (initialized % 100 == 0)
                    trace($"Accounts initialized: {i}");

                initialized++;
            }

            //for (int i = myIndex; i < accounts.Length; i += numPartitions)
            //{
            //    var balanceInquiryOp = new GetBalance() { AccountNumber = accounts[i] };
            //    var balanceInquiryResult = await operationsContext.Perform(balanceInquiryOp);
            //    context.Trace($"Verified balance: {i}");

            //    if (balanceInquiryResult != initialBalance)
            //    {
            //        context.Trace($"Balance after initial deposit for account {accounts[i]} is {balanceInquiryResult}");
            //        throw new System.ArgumentException("Setting initial balance failed.", "accounts[i]");
            //    }
            //}

            if (myIndex == 0)
            {
                initTasks.Add(InitQueueGrain(operationsContext));
            }

            await Task.WhenAll(initTasks);

            TimeSpan time = stopwatch.Elapsed;
            stopwatch.Stop();

            trace($"Finished initializing accounts; {initialized} initialized in {time.TotalMilliseconds} milliseconds.");

        }

        private static async Task InitQueueGrain(IContext operationsContext)
        {
            try
            {
                await operationsContext.Enqueue("log", NoOperation.Instance);
            }
            catch (NotImplementedException)
            {
                // not all implementations support workflows.. in that case we don't init the queue
            }
        }

        public static void AddAmount(this Dictionary<Guid, int> reference, Guid key, int amount)
        {
            if (reference.TryGetValue(key, out var cur))
            {
                if (cur == int.MaxValue)
                    return;

                reference[key] = cur + amount;
            }
            else
            {
                reference[key] = amount;
            }
        }

        public static void Trash(this Dictionary<Guid, int> reference, Guid key)
        {
            reference[key] = int.MaxValue;
        }

        public static async Task CheckFinalMoney(BaseParameters parameters, Guid[] accounts, int numPartitions, int myIndex, int maxConcurrency, Dictionary<Guid,int> reference, Action<string> trace)
        {
            var operationsContext = OperationsClient.GetContext(parameters.Implementation);

            if (parameters.NumAccountBuckets > 0)
            {
                operationsContext.PartitionOracle = new Bucketer()
                {
                    NumBuckets = parameters.NumAccountBuckets
                };
            }

            var balanceInquiryTasks = new ThrottledTaskList<Task>(maxConcurrency);

            var stopwatch = new Stopwatch();

            for (int i = myIndex; i < accounts.Length; i += numPartitions)
            {
                var balanceInquiryOp = new GetBalance() { AccountNumber = accounts[i] };
                await balanceInquiryTasks.AddAsync(async () => { 
                    int bal = await operationsContext.Perform(balanceInquiryOp);
                    reference.AddAmount(balanceInquiryOp.AccountNumber, bal);
                });
            }
      
            await Task.WhenAll(balanceInquiryTasks);

            TimeSpan time = stopwatch.Elapsed;
            stopwatch.Stop();

            trace($"Finished reading accounts in {time.TotalMilliseconds} milliseconds.");

        }
 
    }
}
