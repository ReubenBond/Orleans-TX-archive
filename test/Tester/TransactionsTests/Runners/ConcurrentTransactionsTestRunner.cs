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
        [InlineData(TransactionTestConstants.JournaledStateTransactionalGrain2CustomStorage)]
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
        [InlineData(TransactionTestConstants.JournaledStateTransactionalGrain2CustomStorage)]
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
        [InlineData(TransactionTestConstants.JournaledStateTransactionalGrain2CustomStorage)]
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
        [InlineData(TransactionTestConstants.JournaledStateTransactionalGrain2CustomStorage)]
        public virtual async Task WriteTx_then_WriteTx(string transactionTestGrainClassName)
        {
            var grain = RandomTestGrain(transactionTestGrainClassName);

            Assert.Equal(10, await grain.Add(10));
            Assert.Equal(20, await grain.Add(10));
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
        [InlineData(TransactionTestConstants.JournaledStateTransactionalGrain2CustomStorage)]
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
        [InlineData(TransactionTestConstants.JournaledStateTransactionalGrain2CustomStorage)]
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
        [InlineData(TransactionTestConstants.JournaledStateTransactionalGrain2CustomStorage)]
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
        [InlineData(TransactionTestConstants.JournaledStateTransactionalGrain2CustomStorage)]
        public virtual Task TwoSingleObjectReadWriteTransactions_FailingUpgrade(string transactionTestGrainClassName)
        {
            var x = RandomTestGrain(transactionTestGrainClassName);

            return RunTwoTransactions(

                "A", "Read_Add10", new ITransactionTestGrain[] { x, x },
                "B", "Read_Add10", new ITransactionTestGrain[] { x, x },


                new SchedulerStep[]
                {
                            new SchedulerStep("B:TxStart"),
                    new SchedulerStep("A:TxStart"),
                    new SchedulerStep("A:Read"),
                    new SchedulerStep("A:=0"),
                            new SchedulerStep("B:Read"), 
                            new SchedulerStep("B:=0"),
                    new SchedulerStep("A:Add10"), 
                    new SchedulerStep("A:=OrleansTransactionLockUpgradeException"),
                            new SchedulerStep("B:Add10"),
                            new SchedulerStep("B:=10"),
                            new SchedulerStep("B:TxEnd"),
                            new SchedulerStep("B:=Success"),

            });
        }


        [SkippableTheory]
        [InlineData(TransactionTestConstants.JournaledStateTransactionalGrain2)]
        [InlineData(TransactionTestConstants.JournaledStateTransactionalGrain2CustomStorage)]
        public virtual Task TwoSingleObjectReadWriteTransactions_SuccessfulUpgrade(string transactionTestGrainClassName)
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
                    new SchedulerStep("A:Add10"), 
                    new SchedulerStep("A:=10"),
                    new SchedulerStep("A:TxEnd"),
                    new SchedulerStep("A:=Success"),
                            new SchedulerStep("B:Add10"),
                            new SchedulerStep("B:=20"),
                            new SchedulerStep("B:TxEnd"),
                            new SchedulerStep("B:=OrleansBrokenTransactionLockException"),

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
        [InlineData(TransactionTestConstants.JournaledStateTransactionalGrain2CustomStorage)]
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
                    new SchedulerStep("A:=OrleansBrokenTransactionLockException"),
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
        [InlineData(TransactionTestConstants.JournaledStateTransactionalGrain2CustomStorage)]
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
