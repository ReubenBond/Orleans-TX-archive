using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using HelloWorld.Interfaces;
using Orleans;
using Orleans.Runtime;
using Orleans.Runtime.Configuration;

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
        private async Task DOthings()
        {
            var AccountToWithdrawFrom = GrainClient.GrainFactory.GetGrain<IAccountGrain>(Guid.NewGuid());
            var AccountToDepostTo = GrainClient.GrainFactory.GetGrain<IAccountGrain>(Guid.NewGuid());

            var task1 = AccountToWithdrawFrom.Deposit(100);
            var task2 = AccountToDepostTo.Deposit(100);

            await task1;
            await task2;
        }


        private static async Task DoClientWork()
        {
            // example of calling grains from the initialized client
            //var friend = GrainClient.GrainFactory.GetGrain<IHello>(0);
            //var response = await friend.SayHello("Good morning, my friend!");

            //Get a bank account grain that will take care of transfering money from one account to the other.
            var CentralBank = GrainClient.GrainFactory.GetGrain<IBankGrain>(0);

            //Get two bank account grains, that will be used in the sample to transfer from and to.
            var AccountToWithdrawFrom = GrainClient.GrainFactory.GetGrain<IAccountGrain>(Guid.NewGuid());
            var AccountToDepostTo = GrainClient.GrainFactory.GetGrain<IAccountGrain>(Guid.NewGuid());

            //Set initial balances for the accounts to 100.
            var task1 = AccountToWithdrawFrom.Deposit(100);
            var task2 = AccountToDepostTo.Deposit(100);

            await task1;
            await task2;

           // var tasks = new List<Task>();
           // for (int i = 0; i < 10; i++)
           // {
           //     tasks.Add(DOthings);
           // }
           // await Task.WhenAll(tasks);

            Console.WriteLine("Welcome to the Orleans bank, a bank with only two accounts with 100 dollars each, where one can only transfer money from one another ;)");
            Console.WriteLine("Initial balance in Accounts is 100, how much would you like to transfer (This bank only takes integer values as an input)?");
            string readLine = Console.ReadLine();
            int amountToTransfer;
            if (int.TryParse(readLine, out amountToTransfer))
            {

                bool result = await CentralBank.TryTransfer(AccountToWithdrawFrom.GetPrimaryKey(), AccountToDepostTo.GetPrimaryKey(), amountToTransfer);
                if (result) {
                    Console.WriteLine("Transfer completed succesfully");
                }
                else
                {
                    Console.WriteLine("Transfer Failed! did you have enough money?");
                }
            }

                
        }

    }
}
