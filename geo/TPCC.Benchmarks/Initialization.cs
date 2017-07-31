using GeoBenchmarks.Common;
using Orleans;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GeoBenchmarks.Operations;
using System.Diagnostics;
using TPCC.Operations;

namespace TPCC.Benchmarks
{
    public static class Initialization
    {
        /// <summary>
        /// Get the list of accounts
        /// </summary>
        //public static Guid[] GetAccountList(BaseParameters parameters)
        //{
        //    var accounts = new Guid[parameters.Accounts];

        //    // by using the same random seed, we ensure the same list of accounts is used by everyone
        //    var deterministicRandom = new Random(parameters.RandomSeed);

        //    var randomBytes = new byte[16];
        //    for (int i = 0; i < parameters.Accounts; i++)
        //    {
        //        deterministicRandom.NextBytes(randomBytes);
        //        accounts[i] = new Guid(randomBytes);
        //    }

        //    return accounts;
        //}


        /// <summary>
        /// Deposit money to a partition of the accounts
        /// </summary>
        /// <param name="accounts">the accounts</param>
        /// <param name="numPartitions">the total number of partitions</param>
        /// <param name="myIndex">the partition to initialize</param>
        /// <param name="maxConcurrency">the maximum concurrency for issuing requests</param>
        /// <param name="initialBalance">the initial balance to deposit</param>
        /// <returns></returns>
        public static async Task CreateWarehouses(IRobotContext context, BaseParameters parameters, int numPartitions, int myIndex, int maxConcurrency)
        {
            var operationsContext = OperationsClient.GetContext(parameters.Implementation);
            context.Trace($"Creating W00, the only warehouse that will be involved in this experiment...");
            var WarehouseCreationOp = new Operations.Warehouse.CreateWarehouse
            {
                WarehouseId = "W00",
                Name = "Christopher Warehouse",
                Street1 = "Twenty Characters S1",
                Street2 = "Twenty Characters S2",
                City = "Lake Sammamish 1234",
                State = "WA",
                Zip = "98000-123",
                Tax = 0.11,
                Balance = 0
        };
            await operationsContext.Perform(WarehouseCreationOp);
        }

        public static async Task PopulateItems(IRobotContext context, BaseParameters parameters, int numPartitions, int myIndex, int maxConcurrency)
        {
            context.Trace($"");
        }

        public static async Task PopulateCustomers(IRobotContext context, BaseParameters parameters, int numPartitions, int myIndex, int maxConcurrency)
        {
            context.Trace($"");
        }

        public static async Task PopulateStock(IRobotContext context, BaseParameters parameters, int numPartitions, int myIndex, int maxConcurrency)
        {
            context.Trace($"");
        }




        //var depositTasks = new ThrottledTaskList<Task>(maxConcurrency);

        //int initialized = 0;

        //var stopwatch = new Stopwatch();

        //for (int i = myIndex; i < accounts.Length; i += numPartitions)
        //{
        //    var initialDepositOp = new SetBalance() { AccountNumber = accounts[i], Amount = initialBalance };
        //    await depositTasks.AddAsync(operationsContext.Perform(initialDepositOp));
        //    initialized++;
        //}

        //for (int i = myIndex; i < accounts.Length; i += numPartitions)
        //{
        //    var balanceInquiryOp = new GetBalance() { AccountNumber = accounts[i] };
        //    var balanceInquiryResult = await operationsContext.Perform(balanceInquiryOp);

        //    if(balanceInquiryResult != initialBalance)
        //    {
        //        context.Trace($"Balance after initial deposit for account {accounts[i]} is {balanceInquiryResult}");
        //        throw new System.ArgumentException("Setting initial balance failed.", "accounts[i]");
        //    }
        //}

        //TimeSpan time = stopwatch.Elapsed;
        //stopwatch.Stop();

        //context.Trace($"Finished initializing accounts; {initialized} initialized in {time.TotalMilliseconds} milliseconds.");

        //await Task.WhenAll(depositTasks);
    }
    }

