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
        public static async Task CreateWarehouses(IRobotContext context, BaseParameters parameters, int myIndex)
        {
            if (myIndex == 1)
            {
                var operationsContext = OperationsClient.GetContext(parameters.Implementation);
                context.Trace($"Creating W00, the only warehouse that will be involved in this experiment...");
                var WarehouseCreationOp = new Operations.Warehouse.CreateWarehouse
                {
                    WarehouseId = "W00",
                    Name = "Christopher Warehouse",
                    Street1 = "Twenty Characters S1",
                    Street2 = "Twenty Characters S2",
                    City = "Sammamish City 0000",
                    State = "WA",
                    Zip = "98000-000",
                    Tax = 0.11,
                    Balance = 0
                };
                await operationsContext.Perform(WarehouseCreationOp);
                context.Trace($"Done with Warehouse creation.");
            }
            else
            {
                context.Trace($"I'm worker {myIndex}, not suppossed to create warehouses.");
            }
        }

        public static async Task CreateDistricts(IRobotContext context, BaseParameters parameters, int myIndex)
        {
            if (myIndex == 1)
            {
                var operationsContext = OperationsClient.GetContext(parameters.Implementation);
                context.Trace($"Creating Districts in W00...");
                List<Task<bool>> DistrictCreationTasks = new List<Task<bool>>();
                for (int i=0; i<10; i++)
                {
                    var DistrictCreationOp = new Operations.District.CreateDistrict
                    {
                        DistrictId = "W00-D"+ i.ToString(),
                        Name = "District0"+(i).ToString(),
                        Street1 = "District" + (i).ToString() + "StreetName1",
                        Street2 = "District" + (i).ToString() + "StreetName2",
                        City = "Sammamish City 000" + (i).ToString(),
                        State = "WA",
                        Zip = "98000-00" + (i).ToString(),
                        Tax = i,
                        Balance = 0
                    };
                    DistrictCreationTasks.Add(operationsContext.Perform(DistrictCreationOp));
                }
                await Task.WhenAll(DistrictCreationTasks);
                foreach (Task<bool> Task in DistrictCreationTasks)
                {
                    if (!Task.Result)
                    {
                        throw new Exception("Failed while trying to create districts!");
                    }
                }
                context.Trace($"Done with District creation.");
            }
            else
            {
                context.Trace($"I'm worker {myIndex}, not suppossed to create districts.");
            }
        }

        public static async Task PopulateItems(IRobotContext context, BaseParameters parameters, int numPartitions, int myIndex, int maxConcurrency)
        {

            context.Trace($"");
            var operationsContext = OperationsClient.GetContext(parameters.Implementation);

            var itemCreationTasks = new ThrottledTaskList<Task>(maxConcurrency);

            int initialized = 0;

            var stopwatch = new Stopwatch();

            Random rnd = new Random();
            string Data;
            for (int i = myIndex; i < 99999; i += numPartitions)
            {
                if (rnd.Next(1, 100) <= 10)
                { // the item is "original"
                    Data = "this is an original item " + i.ToString("00000") + " that can solve all pr";
                }
                else
                { // the item is not original
                    Data = "this is an interesting item " + i.ToString("00000") + " that can solve all";
                }
                var ItemCreationOp = new Operations.Item.CreateItem
                {
                    ItemId = "W00-I" + i.ToString("00000"),
                    ImageId = rnd.Next(1, 10000).ToString(),
                    Name = "Item" + (i).ToString("00000") + "fill toreach 24",
                    Price = i + 1,
                    Data = Data,
                };    
                await itemCreationTasks.AddAsync(operationsContext.Perform(ItemCreationOp));
                initialized++;
            }

            await Task.WhenAll(itemCreationTasks);


            TimeSpan time = stopwatch.Elapsed;
            stopwatch.Stop();

            context.Trace($"Finished initializing items; {initialized} initialized in {time.TotalMilliseconds} milliseconds.");

        }

        public static async Task PopulateCustomers(IRobotContext context, BaseParameters parameters, int numPartitions, int myIndex, int maxConcurrency)
        {
            context.Trace($"");
        }

        public static async Task PopulateStock(IRobotContext context, BaseParameters parameters, int numPartitions, int myIndex, int maxConcurrency)
        {
            context.Trace($"");
        }
    }
    }

