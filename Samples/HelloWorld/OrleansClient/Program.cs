using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using HelloWorld.Interfaces;
using Orleans;
using Orleans.Runtime;
using Orleans.Runtime.Configuration;
using Operations;
using HelloWorldOperations;

namespace OrleansClient
{
    /// <summary>
    /// Orleans test silo client
    /// </summary>
    public class Program
    {
        static int Main(string[] args)
        {
            var config = ClientConfiguration.LocalhostSilo();
            try
            {
                InitializeWithRetries(config, initializeAttemptsBeforeFailing: 5);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Orleans client initialization failed failed due to {ex}");

                Console.ReadLine();
                return 1;
            }

            DoClientWork().Wait();

            Console.WriteLine("Press any key to finish.");
            Console.ReadKey();

            return 0;
        }

        private static void InitializeWithRetries(ClientConfiguration config, int initializeAttemptsBeforeFailing)
        {
            int attempt = 0;
            while (true)
            {
                try
                {
                    GrainClient.Initialize(config);
                    Console.WriteLine("Client successfully connect to silo host");
                    break;
                }
                catch (SiloUnavailableException)
                {
                    attempt++;
                    Console.WriteLine($"Attempt {attempt} of {initializeAttemptsBeforeFailing} failed to initialize the Orleans client.");
                    if (attempt > initializeAttemptsBeforeFailing)
                    {
                        throw;
                    }
                    Thread.Sleep(TimeSpan.FromSeconds(2));
                }
            }
        }
        //private async Task DOthings()
        //{
        //    var AccountToWithdrawFrom = GrainClient.GrainFactory.GetGrain<IAccountGrain>(Guid.NewGuid());
        //    var AccountToDepostTo = GrainClient.GrainFactory.GetGrain<IAccountGrain>(Guid.NewGuid());

        //    var task1 = AccountToWithdrawFrom.Deposit(100);
        //    var task2 = AccountToDepostTo.Deposit(100);

        //    await task1;
        //    await task2;
        //}

        private static async Task CheckBalance(IAccountGrain account, int expected)
        {
            var actual = await account.CheckBalance();
            if (actual != expected)
            {
                throw new Exception($"Something went wrong: An account has {actual} in it, and should have {expected}");
            }
        }

        private static async Task DoClientWork()
        {

            try
            {
                // get the context for performing operations

                var context = OperationsClient.GetContext(GrainImplementations.TransactionalState);
                //var context = OperationsClient.GetContext(GrainImplementations.TransactionalJournaledState);
                //var context = OperationsClient.GetContext(GrainImplementations.Grain);
                //var context = OperationsClient.GetContext(GrainImplementations.JournaledGrain);
                //var context = OperationsClient.GetContext(GrainImplementations.TheNewOne);

                //Get a bank account grain that will take care of transfering money from one account to the other.
                Console.WriteLine("Getting a bank to issue transfers to...");
                var CentralBank = GrainClient.GrainFactory.GetGrain<IBankGrain>(0);
                Console.WriteLine("Done.");

                // some variables
                int accountNum = 500; //number of bank accounts in the execution
                int transferNum = 50; // number of transfers executed
                int initialBalance = 1000; // initial balance of each account
                int transferAmmount = 80; // ammount of money to transfer in each transference.

                // Activate some account grains
                Console.WriteLine("Activating accounts...");
                var Accounts = new List<Guid>();
                for (int i = 1; i <= accountNum; i++)
                {
                    Accounts.Add(Guid.NewGuid());
                }
                Console.WriteLine("Done.");

                // Now let's put some money on these accounts, "initialBalance" in each of them in parallel.
                Console.WriteLine("Adding some initial balance to all activated accounts...");
                var depositTasks = new List<Task>();
                foreach (var account in Accounts)
                {
                    var op = new Deposit() { AccountNumber = account, Amount = initialBalance };
                    depositTasks.Add(context.Perform(op));
                }
                Console.WriteLine("Launched, waiting for tasks to finish...");
                await Task.WhenAll(depositTasks);
                Console.WriteLine("Done.");


                // Check that all accounts actually do have "initialBalance" in them.
                // todo: unify this code in a function
                var checkBalanceTasks = new List<Task>();
                var AccountBalances = new List<Task<int>>();
                // for that we first read the balances in parallel...
                Console.WriteLine("Checking now that all the balances have the ammount just deposited...");
                foreach (var account in Accounts)
                {
                    var op = new BalanceInquiry { AccountNumber = account };
                    checkBalanceTasks.Add(context.Perform(op));
                }
                await Task.WhenAll(checkBalanceTasks);
                Console.WriteLine("Done checking account balance with correct results: all of them have {0} in them", initialBalance);

                Console.WriteLine("Now performing the transfers...");
                // now perform the transfers...\
                Random random = new Random(42);
                int posAccToWithdrawFrom, posAccToDepositTo;
                var transferTasks = new List<Task>();
                for (int i = 0; i < transferNum; i++)
                {
                    // chose two different accounts at random from the account list
                    // (the destination account is the next in the list).
                    posAccToWithdrawFrom = random.Next(0, accountNum);
                    // make sure not to go out of the bounds of the array.
                    posAccToDepositTo = (posAccToWithdrawFrom + 1) % (accountNum - 1);
                    // add the transfer to be run async.
                    var op = new Transfer { From = Accounts[posAccToDepositTo], To = Accounts[posAccToDepositTo], Amount = transferAmmount };

                    transferTasks.Add(context.Perform(op));
                }
                Console.WriteLine("Sent all transfer requests... Waiting for them to finish...");
                await Task.WhenAll(transferTasks);
                Console.WriteLine("Done.");

                Console.WriteLine("Check that money was not lost in the process, or created out of thin air...");
                // for that we first read the balances in parallel...
                List<Task<int>> checkFinalBalanceTasks = new List<Task<int>>();
                foreach (var account in Accounts)
                {
                    var op = new BalanceInquiry { AccountNumber = account };
                    checkFinalBalanceTasks.Add(context.Perform(op));
                }
                await Task.WhenAll(checkFinalBalanceTasks);

                var finalMoneyInBank = checkFinalBalanceTasks
                     .Select(t => t.Result)
                     .Sum();

                // now check that the total amount equals what was initially deposited in them.
                if (finalMoneyInBank == (accountNum * initialBalance))
                {
                    Console.WriteLine("SUCCESS: All transfer transactions were executed without money leacks...");
                }
                else
                {
                    Console.WriteLine("ERROR: The bank should have {0} and has {1}", (accountNum * initialBalance), finalMoneyInBank);
                }

            }
            catch (Exception e)
            {
                System.Diagnostics.Debugger.Break();
                Console.WriteLine($"ERROR: an exception was thrown: {e}");

            }

        }
    }
}
