using GeoBenchmarks.Common;
using Orleans;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Transfer.Operations.Account;
using GeoBenchmarks.Operations;
using System.Diagnostics;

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
            int pos = partition;
            while (pos < accounts.Length)
            {
                list.Add(accounts[pos]);
                pos += numPartitions;
            }
            return list;
        }

        public static async Task SetLogLevels(BaseParameters parameters, Action<string> trace)
        {
            try
            {
                var loglevels = parameters.OrleansLogLevels().ToList();
                var mgtgrain = GrainClient.GrainFactory.GetGrain<Orleans.Runtime.IManagementGrain>(0);
                var hosts = (await mgtgrain.GetHosts(true)).Keys.ToArray();
                foreach (var kvp in loglevels)
                    foreach (var host in hosts)
                        try
                        {
                            await mgtgrain.SetLogLevel(new Orleans.Runtime.SiloAddress[1] { host }, kvp.Key, (int)kvp.Value);
                            trace($"{host} logger {kvp.Key}={kvp.Value}");
                        }
                        catch (ArgumentException)
                        {
                            trace($"{host} logger {kvp.Key} not found");
                        }         
            }
            catch (Exception e)
            {
                trace($"Error setting log level: {e}");
            }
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

            var depositTasks = new ThrottledTaskList<Task>(maxConcurrency);

            int initialized = 0;

            var stopwatch = new Stopwatch();

            for (int i = myIndex; i < accounts.Length; i += numPartitions)
            {
                var initialDepositOp = new SetBalance() { AccountNumber = accounts[i], Amount = initialBalance };
                await depositTasks.AddAsync(operationsContext.Perform(initialDepositOp));

                if (i % 100 == 0)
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

            await Task.WhenAll(depositTasks);

            TimeSpan time = stopwatch.Elapsed;
            stopwatch.Stop();

            trace($"Finished initializing accounts; {initialized} initialized in {time.TotalMilliseconds} milliseconds.");

        }
    }
}
