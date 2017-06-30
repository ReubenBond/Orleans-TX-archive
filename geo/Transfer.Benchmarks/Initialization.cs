using GeoBenchmarks.Common;
using Orleans;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Transfer.Operations.Account;
using GeoBenchmarks.Operations;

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


        /// <summary>
        /// Deposit money to a partition of the accounts
        /// </summary>
        /// <param name="accounts">the accounts</param>
        /// <param name="numPartitions">the total number of partitions</param>
        /// <param name="myIndex">the partition to initialize</param>
        /// <param name="maxConcurrency">the maximum concurrency for issuing requests</param>
        /// <param name="initialBalance">the initial balance to deposit</param>
        /// <returns></returns>
        public static async Task DepositInitialMoney(BaseParameters parameters, Guid[] accounts, int numPartitions, int myIndex, int maxConcurrency, int initialBalance)
        {
            if (parameters.Transactional)
            {
                var context = OperationsClient.GetContext(GrainImplementations.TransactionalState);

                // TODO: Duplicated, refactor when context is extracted.
                var depositTasks = new ThrottledTaskList<Task>(maxConcurrency);
                for (int i = myIndex; i < accounts.Length; i += numPartitions)
                {
                    var op = new Deposit() { AccountNumber = accounts[i], Amount = initialBalance };
                    depositTasks.Add(context.Perform(op));
                }
                await Task.WhenAll(depositTasks);
            }
            else
            {
                var context = OperationsClient.GetContext(GrainImplementations.Grain);

                var depositTasks = new ThrottledTaskList<Task>(maxConcurrency);
                for (int i = myIndex; i < accounts.Length; i += numPartitions)
                {
                    var op = new Deposit() { AccountNumber = accounts[i], Amount = initialBalance };
                    depositTasks.Add(context.Perform(op));
                }
                await Task.WhenAll(depositTasks);
            }
        } 
    }
}
