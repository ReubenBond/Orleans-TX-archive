using System;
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

                //Create a bank account grain that will take care of transfering money from one account to the other.
                var CentralBank = GrainClient.GrainFactory.GetGrain<IBankGrain>(0);

                //Create two bank account grains, that will be used in the sample to transfer from and to.
                var AccountToWithdrawFrom = GrainClient.GrainFactory.GetGrain<IAccountGrain>(Guid.NewGuid());
                var AccountToDepostTo = GrainClient.GrainFactory.GetGrain<IAccountGrain>(Guid.NewGuid());

                //Set initial balances for the accounts to 100.
                AccountToWithdrawFrom.Deposit(100);
                AccountToDepostTo.Deposit(100);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Orleans client initialization failed failed due to {ex}");

                Console.ReadLine();
                return 1;
            }

            DoClientWork().Wait();
            Console.WriteLine("Welcome to the Orleans bank, a bank with only two accounts with 100 dollars each, where one can only transfer money from one another ;)");
            Console.WriteLine("Initial balance in Accounts is 100, how much would you like to transfer ");
            Console.ReadLine();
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

        private static async Task DoClientWork()
        {
            // example of calling grains from the initialized client
            var friend = GrainClient.GrainFactory.GetGrain<IHello>(0);
            var response = await friend.SayHello("Good morning, my friend!");
            Console.WriteLine("\n\n{0}\n\n", response);
        }

    }
}
