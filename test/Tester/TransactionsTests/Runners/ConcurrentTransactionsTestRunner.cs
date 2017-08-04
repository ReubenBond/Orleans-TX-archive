using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Orleans;
using Test.TransactionsTests;
using UnitTests.GrainInterfaces;
using Xunit;
using Xunit.Abstractions;
using Orleans.Runtime;
using Orleans.Transactions;
using System.Threading;

namespace Tester.TransactionsTests.Runners
{
    /// <summary>
    /// A series of tests that run multiple transactions and can interleave them
    /// deterministically using a single-step scheduler grain. This allows us to test 
    /// the concurrency control mechanism and produce specific exceptions.
    /// </summary>
    public abstract class ConcurrentTransactionsTestRunner : TransactionTestRunnerBase
    {
        protected ConcurrentTransactionsTestRunner(IGrainFactory grainFactory, ITestOutputHelper output)
            : base(grainFactory, output)
        {
        }

        [SkippableTheory]
        [InlineData(TransactionTestConstants.SingleStateTransactionalGrain)]
        [InlineData(TransactionTestConstants.JournaledStateTransactionalGrain)]
        [InlineData(TransactionTestConstants.JournaledStateTransactionalGrainCustomStorage)]
        [InlineData(TransactionTestConstants.JournaledStateTransactionalGrain2)]
        public virtual async Task ReadTx_then_ReadTx(string transactionTestGrainClassName)
        {
            ITransactionTestGrain grain = RandomTestGrain(transactionTestGrainClassName);

            Assert.Equal(0, await grain.Get());
            Assert.Equal(0, await grain.Get());
        }

        [SkippableTheory]
        [InlineData(TransactionTestConstants.SingleStateTransactionalGrain)]
        [InlineData(TransactionTestConstants.JournaledStateTransactionalGrain)]
        [InlineData(TransactionTestConstants.JournaledStateTransactionalGrainCustomStorage)]
        [InlineData(TransactionTestConstants.JournaledStateTransactionalGrain2)]
        public virtual async Task ReadTx_then_WriteTx(string transactionTestGrainClassName)
        {
            var grain = RandomTestGrain(transactionTestGrainClassName);

            Assert.Equal(0, await grain.Get());
            Assert.Equal(10, await grain.Add(10));
        }

        [SkippableTheory]
        [InlineData(TransactionTestConstants.SingleStateTransactionalGrain)]
        [InlineData(TransactionTestConstants.JournaledStateTransactionalGrain)]
        [InlineData(TransactionTestConstants.JournaledStateTransactionalGrainCustomStorage)]
        [InlineData(TransactionTestConstants.JournaledStateTransactionalGrain2)]
        public virtual async Task WriteTx_then_ReadTx(string transactionTestGrainClassName)
        {
            var grain = RandomTestGrain(transactionTestGrainClassName);

            Assert.Equal(10, await grain.Add(10));
            Assert.Equal(10, await grain.Get());
        }

        [SkippableTheory]
        [InlineData(TransactionTestConstants.SingleStateTransactionalGrain)]
        [InlineData(TransactionTestConstants.JournaledStateTransactionalGrain)]
        [InlineData(TransactionTestConstants.JournaledStateTransactionalGrainCustomStorage)]
        [InlineData(TransactionTestConstants.JournaledStateTransactionalGrain2)]
        public virtual async Task WriteTx_then_WriteTx(string transactionTestGrainClassName)
        {
            var grain = RandomTestGrain(transactionTestGrainClassName);

            Assert.Equal(10, await grain.Add(10));
            Assert.Equal(20, await grain.Add(10));
        }

        [SkippableTheory]
        [InlineData(TransactionTestConstants.SingleStateTransactionalGrain, 30)]
        [InlineData(TransactionTestConstants.JournaledStateTransactionalGrain, 30)]
        [InlineData(TransactionTestConstants.JournaledStateTransactionalGrainCustomStorage, 30)]
        [InlineData(TransactionTestConstants.SingleStateTransactionalGrain, 1000)]
        [InlineData(TransactionTestConstants.JournaledStateTransactionalGrain, 1000)]
        [InlineData(TransactionTestConstants.JournaledStateTransactionalGrainCustomStorage, 1000)]
        public virtual async Task AtomicTransferStressTest(string transactionTestGrainClassName, int concurrentTransferBound)
        {
            // some variables
            int accountNum = 1000; //number of bank accounts in the execution
            int transferNum = 1; // number of transfers executed
            int initialBalance = 1000000; // initial balance of each account
            int transferAmmount = 1; // ammount of money to transfer in each transference.

            var accounts = new List<ITransactionTestGrain>();

            await RunWithTimeout("Balance Initialization", 20000, async () =>
            {
                var initTasks = new ThrottledTaskList<Task>(100);
                for (int i = 1; i <= accountNum; i++)
                {
                    if (i % 10 == 0)
                        output.WriteLine($"Initializing account {i}");

                    var account = RandomTestGrain(transactionTestGrainClassName);
                    await initTasks.AddAsync(account.Add(initialBalance));
                    accounts.Add(account);
                }
                await Task.WhenAll(initTasks);
            });

            await RunWithTimeout("Check Balances", 20000, async () =>
            {
                var checkBalanceTasks = new ThrottledTaskList<Task>(100);
                foreach (var account in accounts)
                {
                    await checkBalanceTasks.AddAsync(async () =>
                    {
                        var actual = await account.Get();
                        if (actual != initialBalance)
                        {
                            throw new Exception($"Something went wrong: An account has {actual} in it, and should have {initialBalance}");
                        }
                    });
                }
                await Task.WhenAll(checkBalanceTasks);
            });

            await RunWithTimeout("Perform Transfers", 35000, async () =>
            {
                var coordinator = this.grainFactory.GetGrain<ITransactionCoordinatorGrain>(Guid.NewGuid());
                Random random = new Random(42);
                int posAccToWithdrawFrom, posAccToDepositTo;
                var transferTasks = new ThrottledTaskList<Task<bool>>(concurrentTransferBound);
                for (int i = 0; i < transferNum; i++)
                {
                    // chose two different accounts at random from the account list
                    // (the destination account is the next in the list).
                    posAccToWithdrawFrom = random.Next(0, accountNum);
                    // make sure not to go out of the bounds of the array.
                    posAccToDepositTo = (posAccToWithdrawFrom + concurrentTransferBound) % accountNum;
                    // add the transfer to be run async.
                    await transferTasks.AddAsync(TryTransfer(coordinator, accounts[posAccToWithdrawFrom], accounts[posAccToDepositTo], transferAmmount));
                }
                output.WriteLine("Sent all transfer requests... Waiting for them to finish...");
                await Task.WhenAll(transferTasks);
                var numAborted = transferTasks.Count(t => !t.Result);
                output.WriteLine($"Done. {numAborted} of {transferNum} transactions aborted, {(double)numAborted / transferNum:P3}.");
            });

            await RunWithTimeout("Check Result", 20000, async () => 
            {
                output.WriteLine("Check that money was not lost in the process, or created out of thin air...");
                var finalMoneyInBank = await ComputeFinalBalance(accounts);
                //var finalMoneyInBank = await coordinator.ComputeSum(accounts, 100);

                if (finalMoneyInBank == (accountNum * initialBalance))
                {
                    output.WriteLine("All transactions were executed and final bank balance was verified.");
                }
                else
                {
                    output.WriteLine("ERROR: The bank should have {0} and has {1}", (accountNum * initialBalance), finalMoneyInBank);
                }
            });
        }

        private async Task RunWithTimeout(string name, int msec, Func<Task> test)
        {
            output.WriteLine("--- Starting {0}", name);
            var stopwatch = new System.Diagnostics.Stopwatch();
            stopwatch.Start();
            var testtask = test();
            await Task.WhenAny(testtask, Task.Delay(System.Diagnostics.Debugger.IsAttached ? 3600000 : msec));
            stopwatch.Stop();
            if (!testtask.IsCompleted)
            {
                output.WriteLine("--- {0} Timed out after {1})", name, stopwatch.Elapsed);
                Assert.True(false, string.Format("{0} took too long, timed out", name));
            }
            try // see if there was an exception and print it for logging
            {
                await testtask;
                output.WriteLine("--- {0} Done (elapsed = {1})", name, stopwatch.Elapsed);
            }
            catch (Exception e)
            {
                output.WriteLine("--- Exception observed in {0}: {1})", name, e);
                throw;
            }
        }

        private async Task<int> ComputeFinalBalance(List<ITransactionTestGrain> accounts)
        {
            int triesPerGrain = 10;
            var checkFinalBalanceTasks = new ThrottledTaskList<Task<int>>(100);
            foreach (var account in accounts)
            {
                await checkFinalBalanceTasks.AddAsync(async () =>
                {
                    try
                    {
                        return await RunWithRetries(triesPerGrain, () => account.Get());
                    }
                    catch (OrleansCascadingAbortException e)
                    {
                        var msg = $"Could not read grain {account.GetPrimaryKey()} even after {triesPerGrain} tries";
                        output.WriteLine(msg);
                        throw new Exception(msg);
                    }
                });
            }
            await Task.WhenAll(checkFinalBalanceTasks);
            return checkFinalBalanceTasks.Select(t => t.Result).Sum();
        }
      

        private async Task<bool> TryTransfer(ITransactionCoordinatorGrain coordinator, ITransactionTestGrain from, ITransactionTestGrain to, int amount)
        {
            try
            {
                await coordinator.Transfer(from, to, amount);
                return true;
            }
            catch(OrleansTransactionWaitDieException)
            {
                return false;
            }
            catch (OrleansCascadingAbortException)
            {
                return false;
            }
            catch (OrleansPrepareFailedException)
            {
                return false;
            }
            catch (OrleansTransactionTimeoutException)
            {
                return false;
            }
            catch(OrleansValidationFailedException)
            {
                return false;
            }
            catch (TimeoutException)
            {
                return false;
            }
        }

        private async Task<T> RunWithRetries<T>(int tries, Func<Task<T>> query)
        {
            while (tries-- > 1)
            {
                try
                {
                    return await query();
                }
                catch (OrleansCascadingAbortException)
                {
                    // due to optimistic reading we may read state of aborted transactions
                    // which causes cascading abort
                    await Task.Delay(20000);
                }
            }
            // last try - don't catch
            return await query();
        }

      
       

       

        private async Task RunTwoTransactions(
            string idA, string chosenTransactionA, ITransactionTestGrain[] grainsA,
            string idB, string chosenTransactionB, ITransactionTestGrain[] grainsB,
            IEnumerable<SchedulerStep> schedule)
        {
            var scheduler = grainFactory.GetGrain<ISchedulerGrain>(Guid.NewGuid());
            var runner = grainFactory.GetGrain<ITransactionRunner>(Guid.NewGuid());

            await scheduler.Initialize(schedule, TimeSpan.FromSeconds(5));

            var transactionA = runner.Run(idA, chosenTransactionA, scheduler, grainsA);
            var transactionB = runner.Run(idB, chosenTransactionB, scheduler, grainsB);

            await scheduler.Finish();
            await transactionA;
            await transactionB;
        }

        private async Task RunTwoTransactionsAndDeactivation(
           string idA, string chosenTransactionA, ITransactionTestGrain[] grainsA,
           string idB, string chosenTransactionB, ITransactionTestGrain[] grainsB,
           string idC, ITransactionTestGrain grain,
           IEnumerable<SchedulerStep> schedule)
        {
            var scheduler = grainFactory.GetGrain<ISchedulerGrain>(Guid.NewGuid());
            var runner = grainFactory.GetGrain<ITransactionRunner>(Guid.NewGuid());

            await scheduler.Initialize(schedule, TimeSpan.FromSeconds(5));

            var transactionA = runner.Run(idA, chosenTransactionA, scheduler, grainsA);
            var transactionB = runner.Run(idB, chosenTransactionB, scheduler, grainsB);
            var deactivation = Deactivate(idC, scheduler, grain);

            await scheduler.Finish();
            await transactionA;
            await transactionB;
            await deactivation;
        }

        public async Task Deactivate(string id, ISchedulerGrain scheduler, ITransactionTestGrain grain)
        {
            await scheduler.Step(id, "Deactivate");
            await grain.Deactivate();
            await scheduler.Step(id, SchedulerStep.CompletionLabel);
        }


        [SkippableTheory]
        [InlineData(TransactionTestConstants.SingleStateTransactionalGrain)]
        [InlineData(TransactionTestConstants.JournaledStateTransactionalGrain)]
        [InlineData(TransactionTestConstants.JournaledStateTransactionalGrainCustomStorage)]
        [InlineData(TransactionTestConstants.JournaledStateTransactionalGrain2)]
        public virtual Task TwoSingleObjectReadWriteTransactions_Separate(string transactionTestGrainClassName)
        {
            var x = RandomTestGrain(transactionTestGrainClassName);

            return RunTwoTransactions(

                "A", "Read_Add10", new ITransactionTestGrain[] { x, x },
                "B", "Read_Add10", new ITransactionTestGrain[] { x, x },

                new SchedulerStep[]
                {
                    new SchedulerStep("A:TxStart"),
                    new SchedulerStep("A:Read"),
                    new SchedulerStep("A:=0"),
                    new SchedulerStep("A:Add10"),
                    new SchedulerStep("A:=10"),
                    new SchedulerStep("A:TxEnd"),
                    new SchedulerStep("A:=Success"),
                            new SchedulerStep("B:TxStart"),
                            new SchedulerStep("B:Read"),
                            new SchedulerStep("B:=10"),
                            new SchedulerStep("B:Add10"),
                            new SchedulerStep("B:=20"),
                            new SchedulerStep("B:TxEnd"),
                            new SchedulerStep("B:=Success"),
                }
            );
        }

        [SkippableTheory]
        [InlineData(TransactionTestConstants.SingleStateTransactionalGrain)]
        [InlineData(TransactionTestConstants.JournaledStateTransactionalGrain)]
        [InlineData(TransactionTestConstants.JournaledStateTransactionalGrainCustomStorage)]
        [InlineData(TransactionTestConstants.JournaledStateTransactionalGrain2)]
        public virtual Task TwoSingleObjectReadWriteTransactions_StartBoth(string transactionTestGrainClassName)
        {
            var x = RandomTestGrain(transactionTestGrainClassName);

            return RunTwoTransactions(

                "A", "Read_Add10", new ITransactionTestGrain[] { x, x },
                "B", "Read_Add10", new ITransactionTestGrain[] { x, x },


                new SchedulerStep[]
                {
                    new SchedulerStep("A:TxStart"),
                            new SchedulerStep("B:TxStart"),
                    new SchedulerStep("A:Read"),
                    new SchedulerStep("A:=0"),
                    new SchedulerStep("A:Add10"),
                    new SchedulerStep("A:=10"),
                    new SchedulerStep("A:TxEnd"),
                    new SchedulerStep("A:=Success"),
                            new SchedulerStep("B:Read"),
                            new SchedulerStep("B:=10"),
                            new SchedulerStep("B:Add10"),
                            new SchedulerStep("B:=20"),
                            new SchedulerStep("B:TxEnd"),
                            new SchedulerStep("B:=Success"),
            });
        }

        [SkippableTheory]
        [InlineData(TransactionTestConstants.SingleStateTransactionalGrain)]
        [InlineData(TransactionTestConstants.JournaledStateTransactionalGrain)]
        [InlineData(TransactionTestConstants.JournaledStateTransactionalGrainCustomStorage)]
        public virtual Task TwoSingleObjectReadWriteTransactions_DependentRead(string transactionTestGrainClassName)
        {
            var x = RandomTestGrain(transactionTestGrainClassName);

            return RunTwoTransactions(

                "A", "Read_Add10", new ITransactionTestGrain[] { x, x },
                "B", "Read_Add10", new ITransactionTestGrain[] { x, x },


                new SchedulerStep[]
                {
                    new SchedulerStep("A:TxStart"),
                    new SchedulerStep("A:Read"),
                    new SchedulerStep("A:=0"),
                    new SchedulerStep("A:Add10"),
                    new SchedulerStep("A:=10"),
                            new SchedulerStep("B:TxStart"),
                            new SchedulerStep("B:Read"),
                            new SchedulerStep("B:=10"),
                    new SchedulerStep("A:TxEnd"),
                    new SchedulerStep("A:=Success"),
                            new SchedulerStep("B:Add10"),
                            new SchedulerStep("B:=20"),
                            new SchedulerStep("B:TxEnd"),
                            new SchedulerStep("B:=Success"),

            });
        }

        [SkippableTheory]
        [InlineData(TransactionTestConstants.JournaledStateTransactionalGrain2)]
        public virtual Task TwoSingleObjectReadWriteTransactions_BlockedDependentRead(string transactionTestGrainClassName)
        {
            var x = RandomTestGrain(transactionTestGrainClassName);

            return RunTwoTransactions(

                "A", "Read_Add10", new ITransactionTestGrain[] { x, x },
                "B", "Read_Add10", new ITransactionTestGrain[] { x, x },


                new SchedulerStep[]
                {
                    new SchedulerStep("A:TxStart"),
                    new SchedulerStep("A:Read"),
                    new SchedulerStep("A:=0"),
                    new SchedulerStep("A:Add10"),
                    new SchedulerStep("A:=10"),
                            new SchedulerStep("B:TxStart"),
                            new SchedulerStep("B:Read"), //blocks
                    new SchedulerStep("A:TxEnd"),
                            new SchedulerStep("B:Release"), //can finish after A ends
                    new SchedulerStep("A:=Success"),
                            new SchedulerStep("B:=10"),
                            new SchedulerStep("B:Add10"),
                            new SchedulerStep("B:=20"),
                            new SchedulerStep("B:TxEnd"),
                            new SchedulerStep("B:=Success"),

            });
        }


        [SkippableTheory]
        [InlineData(TransactionTestConstants.JournaledStateTransactionalGrain2)]
        public virtual Task TwoSingleObjectReadWriteTransactions_BlockRead(string transactionTestGrainClassName)
        {
            var x = RandomTestGrain(transactionTestGrainClassName);

            return RunTwoTransactions(

                "A", "Read_Add10", new ITransactionTestGrain[] { x, x },
                "B", "Read_Add10", new ITransactionTestGrain[] { x, x },


                new SchedulerStep[]
                {
                    new SchedulerStep("A:TxStart"),
                    new SchedulerStep("A:Read"),
                    new SchedulerStep("A:=0"),
                            new SchedulerStep("B:TxStart"),
                            new SchedulerStep("B:Read"), //blocks
                    new SchedulerStep("A:Add10"),
                    new SchedulerStep("A:=10"),
                    new SchedulerStep("A:TxEnd"),
                            new SchedulerStep("B:Release"), //can finish after A ends
                    new SchedulerStep("A:=Success"),
                            new SchedulerStep("B:=10"),
                            new SchedulerStep("B:Add10"),
                            new SchedulerStep("B:=20"),
                            new SchedulerStep("B:TxEnd"),
                            new SchedulerStep("B:=Success"),

            });
        }

        [SkippableTheory]
        [InlineData(TransactionTestConstants.SingleStateTransactionalGrain)]
        [InlineData(TransactionTestConstants.JournaledStateTransactionalGrain)]
        [InlineData(TransactionTestConstants.JournaledStateTransactionalGrainCustomStorage)]
        public virtual Task TwoSingleObjectReadWriteTransactions_DependentWrite(string transactionTestGrainClassName)
        {
            var x = RandomTestGrain(transactionTestGrainClassName);

            return RunTwoTransactions(

                "A", "Read_Add10", new ITransactionTestGrain[] { x, x },
                "B", "Read_Add10", new ITransactionTestGrain[] { x, x },


                new SchedulerStep[]
                {
                    new SchedulerStep("A:TxStart"),
                    new SchedulerStep("A:Read"),
                    new SchedulerStep("A:=0"),
                    new SchedulerStep("A:Add10"),
                    new SchedulerStep("A:=10"),
                            new SchedulerStep("B:TxStart"),
                            new SchedulerStep("B:Read"),
                            new SchedulerStep("B:=10"),
                            new SchedulerStep("B:Add10"),
                            new SchedulerStep("B:=20"),
                    new SchedulerStep("A:TxEnd"),
                    new SchedulerStep("A:=Success"),
                            new SchedulerStep("B:TxEnd"),
                            new SchedulerStep("B:=Success"),

            });
        }

        [SkippableTheory]
        [InlineData(TransactionTestConstants.SingleStateTransactionalGrain)]
        [InlineData(TransactionTestConstants.JournaledStateTransactionalGrain)]
        [InlineData(TransactionTestConstants.JournaledStateTransactionalGrainCustomStorage)]
        public virtual async Task TwoSingleObjectReadWriteTransactions_DependentEndFirst(string transactionTestGrainClassName)
        {
            var x = RandomTestGrain(transactionTestGrainClassName);

            await RunTwoTransactions(

                "A", "Read_Add10", new ITransactionTestGrain[] { x, x },
                "B", "Read_Add10", new ITransactionTestGrain[] { x, x },


                new SchedulerStep[]
                {
                    new SchedulerStep("A:TxStart"),
                    new SchedulerStep("A:Read"),
                    new SchedulerStep("A:=0"),
                    new SchedulerStep("A:Add10"),
                    new SchedulerStep("A:=10"),
                            new SchedulerStep("B:TxStart"),
                            new SchedulerStep("B:Read"),
                            new SchedulerStep("B:=10"),
                            new SchedulerStep("B:Add10"),
                            new SchedulerStep("B:=20"),
                            new SchedulerStep("B:TxEnd"), // gets stuck here because of single-step scheduling
                    new SchedulerStep("A:TxEnd"),
                            new SchedulerStep("B:Release"), // can finish after A ends
                    new SchedulerStep("A:=Success"),
                            new SchedulerStep("B:=Success"),
             });
        }

        [SkippableTheory]
        [InlineData(TransactionTestConstants.SingleStateTransactionalGrain)]
        [InlineData(TransactionTestConstants.JournaledStateTransactionalGrain)]
        [InlineData(TransactionTestConstants.JournaledStateTransactionalGrainCustomStorage)]
        public virtual Task TwoSingleObjectReadWriteTransactions_WriteOverReadVersion(string transactionTestGrainClassName)
        {
            var x = RandomTestGrain(transactionTestGrainClassName);

            return RunTwoTransactions(

                "A", "Read_Add10", new ITransactionTestGrain[] { x, x },
                "B", "Read_Add10", new ITransactionTestGrain[] { x, x },


                new SchedulerStep[]
                {
                    new SchedulerStep("A:TxStart"),
                            new SchedulerStep("B:TxStart"),
                            new SchedulerStep("B:Read"),
                            new SchedulerStep("B:=0"),
                    new SchedulerStep("A:Read"),
                    new SchedulerStep("A:=0"),
                    new SchedulerStep("A:Add10"),
                    new SchedulerStep("A:=OrleansTransactionWaitDieException"),
                            new SchedulerStep("B:Add10"),
                            new SchedulerStep("B:=10"),
                            new SchedulerStep("B:TxEnd"),
                            new SchedulerStep("B:=Success"),
            });
        }

        [SkippableTheory]
        [InlineData(TransactionTestConstants.SingleStateTransactionalGrain)]
        [InlineData(TransactionTestConstants.JournaledStateTransactionalGrain)]
        [InlineData(TransactionTestConstants.JournaledStateTransactionalGrainCustomStorage)]
        public virtual Task TwoSingleObjectReadWriteTransactions_WriteOverWrittenVersion(string transactionTestGrainClassName)
        {
            var x = RandomTestGrain(transactionTestGrainClassName);

            return RunTwoTransactions(

                "A", "Read_Add10", new ITransactionTestGrain[] { x, x },
                "B", "Read_Add10", new ITransactionTestGrain[] { x, x },

                new SchedulerStep[]
                {
                    new SchedulerStep("A:TxStart"),
                    new SchedulerStep("A:Read"),
                    new SchedulerStep("A:=0"),
                            new SchedulerStep("B:TxStart"),
                            new SchedulerStep("B:Read"),
                            new SchedulerStep("B:=0"),
                            new SchedulerStep("B:Add10"),
                            new SchedulerStep("B:=10"),
                    new SchedulerStep("A:Add10"),
                    new SchedulerStep("A:=OrleansTransactionWaitDieException"),
                            new SchedulerStep("B:TxEnd"),
                            new SchedulerStep("B:=Success"),
            });
        }

        [SkippableTheory]
        [InlineData(TransactionTestConstants.SingleStateTransactionalGrain)]
        [InlineData(TransactionTestConstants.JournaledStateTransactionalGrain)]
        [InlineData(TransactionTestConstants.JournaledStateTransactionalGrainCustomStorage)]
        public virtual Task TwoSingleObjectReadWriteTransactions_WriteOverWrittenCommittedVersion(string transactionTestGrainClassName)
        {
            var x = RandomTestGrain(transactionTestGrainClassName);

            return RunTwoTransactions(

                "A", "Read_Add10", new ITransactionTestGrain[] { x, x },
                "B", "Read_Add10", new ITransactionTestGrain[] { x, x },


                new SchedulerStep[]
                {
                    new SchedulerStep("A:TxStart"),
                    new SchedulerStep("A:Read"),
                    new SchedulerStep("A:=0"),
                            new SchedulerStep("B:TxStart"),
                            new SchedulerStep("B:Read"),
                            new SchedulerStep("B:=0"),
                            new SchedulerStep("B:Add10"),
                            new SchedulerStep("B:=10"),
                            new SchedulerStep("B:TxEnd"),
                            new SchedulerStep("B:=Success"),
                    new SchedulerStep("A:Add10"),
                    new SchedulerStep("A:=OrleansTransactionWaitDieException"),
            });
        }

        [SkippableTheory]
        [InlineData(TransactionTestConstants.SingleStateTransactionalGrain, false)]
        [InlineData(TransactionTestConstants.JournaledStateTransactionalGrain, true)]
        [InlineData(TransactionTestConstants.JournaledStateTransactionalGrainCustomStorage, true)]
        public virtual Task TwoSingleObjectReadWriteTransactions_ReadOverwrittenVersion(string transactionTestGrainClassName, bool versionZeroRemainsAvailableForReading)
        {
            var x = RandomTestGrain(transactionTestGrainClassName);

            return RunTwoTransactions(

                "A", "Read", new ITransactionTestGrain[] { x, x },
                "B", "Read_Add10", new ITransactionTestGrain[] { x, x },


               versionZeroRemainsAvailableForReading ?

               // variant 1: can still read version zero after it was overwritten by transaction B
               new SchedulerStep[]
               {
                    new SchedulerStep("A:TxStart"),
                            new SchedulerStep("B:TxStart"),
                            new SchedulerStep("B:Read"),
                            new SchedulerStep("B:=0"),
                            new SchedulerStep("B:Add10"),
                            new SchedulerStep("B:=10"),
                    new SchedulerStep("A:Read"),
                    new SchedulerStep("A:=0"),
                            new SchedulerStep("B:TxEnd"),
                            new SchedulerStep("B:=Success"),
                    new SchedulerStep("A:TxEnd"),
                    new SchedulerStep("A:=Success"),
               }
               :
               // variant 2: version is not preserved
               new SchedulerStep[]
               {
                    new SchedulerStep("A:TxStart"),
                            new SchedulerStep("B:TxStart"),
                            new SchedulerStep("B:Read"),
                            new SchedulerStep("B:=0"),
                            new SchedulerStep("B:Add10"),
                            new SchedulerStep("B:=10"),
                    new SchedulerStep("A:Read"),
                    new SchedulerStep("A:=OrleansTransactionVersionDeletedException"),
                            new SchedulerStep("B:TxEnd"),
                            new SchedulerStep("B:=Success"),
               }
            );
        }

        [SkippableTheory]
        [InlineData(TransactionTestConstants.SingleStateTransactionalGrain)]
        //the following exhibit nondeterminism because the commit from TM does not always arrive
        //[InlineData(TransactionTestConstants.JournaledStateTransactionalGrain)]
        //[InlineData(TransactionTestConstants.JournaledStateTransactionalGrainCustomStorage)]
        public virtual Task TwoSingleObjectReadWriteTransactions_ReadOverwrittenCommittedVersion(string transactionTestGrainClassName)
        {
            var x = RandomTestGrain(transactionTestGrainClassName);

            return RunTwoTransactions(

                "A", "Read", new ITransactionTestGrain[] { x, x },
                "B", "Read_Add10", new ITransactionTestGrain[] { x, x },

               new SchedulerStep[]
               {
                    new SchedulerStep("A:TxStart"),
                            new SchedulerStep("B:TxStart"),
                            new SchedulerStep("B:Read"),
                            new SchedulerStep("B:=0"),
                            new SchedulerStep("B:Add10"),
                            new SchedulerStep("B:=10"),
                            new SchedulerStep("B:TxEnd"),
                            new SchedulerStep("B:=Success"),
                    new SchedulerStep("A:Read"),
                    new SchedulerStep("A:=OrleansTransactionVersionDeletedException"),
               }
           );
        }

        [SkippableTheory]
        [InlineData(TransactionTestConstants.SingleStateTransactionalGrain)]
        [InlineData(TransactionTestConstants.JournaledStateTransactionalGrain)]
        [InlineData(TransactionTestConstants.JournaledStateTransactionalGrainCustomStorage)]
        [InlineData(TransactionTestConstants.JournaledStateTransactionalGrain2)]
        public virtual Task TwoObjects_LoseWrite(string transactionTestGrainClassName)
        {
            var x = RandomTestGrain(transactionTestGrainClassName);
            var y = RandomTestGrain(transactionTestGrainClassName);

            return RunTwoTransactionsAndDeactivation(

                "A", "SetX10_SetY20", new ITransactionTestGrain[] { x, y },
                "B", "ReadX_ReadY", new ITransactionTestGrain[] { x, y },
                "C", y,

                new SchedulerStep[]
                {
                    new SchedulerStep("A:TxStart"),
                    new SchedulerStep("A:SetX10"),
                    new SchedulerStep("A:SetY20"),
                                        new SchedulerStep("C:Deactivate"),
                    new SchedulerStep("A:TxEnd"),
                    new SchedulerStep("A:=OrleansPrepareFailedException"),
                            new SchedulerStep("B:TxStart"),
                            new SchedulerStep("B:ReadX"),
                            new SchedulerStep("B:=0"),
                            new SchedulerStep("B:ReadY"),
                            new SchedulerStep("B:=0"),
                            new SchedulerStep("B:TxEnd"),
                            new SchedulerStep("B:=Success"),
               }
            );
        }

        [SkippableTheory]
        [InlineData(TransactionTestConstants.SingleStateTransactionalGrain)]
        [InlineData(TransactionTestConstants.JournaledStateTransactionalGrain)]
        [InlineData(TransactionTestConstants.JournaledStateTransactionalGrainCustomStorage)]
        [InlineData(TransactionTestConstants.JournaledStateTransactionalGrain2)]
        public virtual Task TwoObjects_ReloadBetween(string transactionTestGrainClassName)
        {
            var x = RandomTestGrain(transactionTestGrainClassName);
            var y = RandomTestGrain(transactionTestGrainClassName);

            return RunTwoTransactionsAndDeactivation(

                "A", "SetX10_SetY20", new ITransactionTestGrain[] { x, y },
                "B", "ReadX_ReadY", new ITransactionTestGrain[] { x, y },
                "C", y,

                new SchedulerStep[]
                {
                    new SchedulerStep("A:TxStart"),
                    new SchedulerStep("A:SetX10"),
                    new SchedulerStep("A:SetY20"),
                    new SchedulerStep("A:TxEnd"),
                    new SchedulerStep("A:=Success"),
                                        new SchedulerStep("C:Deactivate"),
                            new SchedulerStep("B:TxStart"),
                            new SchedulerStep("B:ReadX"),
                            new SchedulerStep("B:=10"),
                            new SchedulerStep("B:ReadY"),
                            new SchedulerStep("B:=20"),
                            new SchedulerStep("B:TxEnd"),
                            new SchedulerStep("B:=Success"),
               }
            );
        }

        [SkippableTheory]
        [InlineData(TransactionTestConstants.SingleStateTransactionalGrain, true)]
        [InlineData(TransactionTestConstants.JournaledStateTransactionalGrain, false)]
        [InlineData(TransactionTestConstants.JournaledStateTransactionalGrainCustomStorage, false)]
        public virtual Task TwoObjects_DeactivateBetweenPrepareAndCommit(string transactionTestGrainClassName, bool canSucceed)
        {
            var x = RandomTestGrain(transactionTestGrainClassName);
            var y = RandomTestGrain(transactionTestGrainClassName);

            return RunTwoTransactionsAndDeactivation(

                "A", "SetX10_SetY20", new ITransactionTestGrain[] { x, y },
                "B", "ReadX_ReadY", new ITransactionTestGrain[] { x, y },
                "C", y,

                canSucceed 
                ? 
                new SchedulerStep[]
                {
                    new SchedulerStep("A:TxStart"),
                    new SchedulerStep("A:SetX10"),
                    new SchedulerStep("A:SetY20"),
                            new SchedulerStep("B:TxStart"),
                            new SchedulerStep("B:ReadX"),
                            new SchedulerStep("B:=10"),
                            new SchedulerStep("B:ReadY"),
                            new SchedulerStep("B:=20"),
                            new SchedulerStep("B:TxEnd"),
                                        new SchedulerStep("C:Deactivate"),
                    new SchedulerStep("A:TxEnd"),
                            new SchedulerStep("B:Release"),
                    new SchedulerStep("A:=Success"),
                            new SchedulerStep("B:=Success"),
                }
                :
                new SchedulerStep[]
                {
                    new SchedulerStep("A:TxStart"),
                    new SchedulerStep("A:SetX10"),
                    new SchedulerStep("A:SetY20"),
                            new SchedulerStep("B:TxStart"),
                            new SchedulerStep("B:ReadX"),
                            new SchedulerStep("B:=10"),
                            new SchedulerStep("B:ReadY"),
                            new SchedulerStep("B:=20"),
                            new SchedulerStep("B:TxEnd"),
                                        new SchedulerStep("C:Deactivate"),
                    new SchedulerStep("A:TxEnd"),
                            new SchedulerStep("B:Release"),
                    new SchedulerStep("A:=OrleansPrepareFailedException"),
                            new SchedulerStep("B:=OrleansCascadingAbortException"),
               }
            );
        }

        [SkippableTheory]
        [InlineData(TransactionTestConstants.SingleStateTransactionalGrain)]
        [InlineData(TransactionTestConstants.JournaledStateTransactionalGrain)]
        [InlineData(TransactionTestConstants.JournaledStateTransactionalGrainCustomStorage)]
        public virtual Task TwoObjects_ViolateWriteLowerBound(string transactionTestGrainClassName)
        {
            var x = RandomTestGrain(transactionTestGrainClassName);
            var y = RandomTestGrain(transactionTestGrainClassName);

            return RunTwoTransactions(

                "A", "SetX10_SetY20", new ITransactionTestGrain[] { x, y },
                "B", "ReadX_ReadY", new ITransactionTestGrain[] { x, y },

                new SchedulerStep[]
                {
                    new SchedulerStep("A:TxStart"),
                    new SchedulerStep("A:SetX10"),
                            new SchedulerStep("B:TxStart"),
                            new SchedulerStep("B:ReadX"),
                            new SchedulerStep("B:=10"),
                            new SchedulerStep("B:ReadY"),
                            new SchedulerStep("B:=0"),
                            new SchedulerStep("B:TxEnd"), // blocks
                    new SchedulerStep("A:SetY20"),
                            new SchedulerStep("B:Release"),
                    new SchedulerStep("A:=OrleansTransactionWaitDieException"),
                            new SchedulerStep("B:=OrleansCascadingAbortException"),
               }
            );
        }

        [SkippableTheory]
        [InlineData(TransactionTestConstants.SingleStateTransactionalGrain)]
        [InlineData(TransactionTestConstants.JournaledStateTransactionalGrain)]
        [InlineData(TransactionTestConstants.JournaledStateTransactionalGrainCustomStorage)]
        public virtual Task TwoObjects_ViolatePersistedWriteLowerBound(string transactionTestGrainClassName)
        {
            var x = RandomTestGrain(transactionTestGrainClassName);
            var y = RandomTestGrain(transactionTestGrainClassName);

            return RunTwoTransactionsAndDeactivation(

                "A", "SetX10_SetY20", new ITransactionTestGrain[] { x, y },
                "B", "ReadX_ReadY", new ITransactionTestGrain[] { x, y },
                "C", y,

                new SchedulerStep[]
                {
                    new SchedulerStep("A:TxStart"),
                    new SchedulerStep("A:SetX10"),
                            new SchedulerStep("B:TxStart"),
                            new SchedulerStep("B:ReadX"),
                            new SchedulerStep("B:=10"),
                            new SchedulerStep("B:ReadY"),
                            new SchedulerStep("B:=0"),
                            new SchedulerStep("B:TxEnd"), // blocks
                                        new SchedulerStep("C:Deactivate"),
                    new SchedulerStep("A:SetY20"),
                            new SchedulerStep("B:Release"),
                    new SchedulerStep("A:=OrleansTransactionWaitDieException"),
                            new SchedulerStep("B:=OrleansCascadingAbortException"),
               }
            );
        }
    }
}
