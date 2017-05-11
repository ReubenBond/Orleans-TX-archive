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

namespace Tester.TransactionsTests
{
    /// <summary>
    /// A series of tests that run multiple transactions and can interleave them
    /// deterministically using a single-step scheduler grain. This allows us to test 
    /// the concurrency control mechanism and produce specific exceptions.
    /// </summary>
    public abstract class ConcurrentTransactionsTestRunner : TransactionTestRunnerBase
    {
        protected ConcurrentTransactionsTestRunner(IGrainFactory grainFactory, ITestOutputHelper output, string grainClass = null)
            : base(grainFactory, output, grainClass)
        {
        }

        protected abstract bool VersionZeroRemainsAvailableForReading { get; }
        
        [SkippableFact]
        public virtual async Task ReadTx_then_ReadTx()
        {
            ITransactionTestGrain grain = RandomTestGrain();

            Assert.Equal(0, await grain.Get());
            Assert.Equal(0, await grain.Get());
        }

        [SkippableFact]
        public virtual async Task ReadTx_then_WriteTx()
        {
            var grain = RandomTestGrain();

            Assert.Equal(0, await grain.Get());
            Assert.Equal(10, await grain.Add(10));
        }

        [SkippableFact]
        public virtual async Task WriteTx_then_ReadTx()
        {
            var grain = RandomTestGrain();

            Assert.Equal(10, await grain.Add(10));
            Assert.Equal(10, await grain.Get());
        }

        [SkippableFact]
        public virtual async Task WriteTx_then_WriteTx()
        {
            var grain = RandomTestGrain();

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


        [SkippableFact]
        public virtual Task TwoSingleObjectReadWriteTransactions_Separate()
        {
            var x = RandomTestGrain();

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

        [SkippableFact]
        public virtual Task TwoSingleObjectReadWriteTransactions_StartBoth()
        {
            var x = RandomTestGrain();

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

        [SkippableFact]
        public virtual Task TwoSingleObjectReadWriteTransactions_DependentRead()
        {
            var x = RandomTestGrain();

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

        [SkippableFact]
        public virtual Task TwoSingleObjectReadWriteTransactions_DependentWrite()
        {
            var x = RandomTestGrain();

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
        [SkippableFact]
        public virtual async Task TwoSingleObjectReadWriteTransactions_DependentEndFirst()
        {
            var x = RandomTestGrain();

            var e = await Assert.ThrowsAsync<OrleansException>(async () => await RunTwoTransactions(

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
             }));

            Assert.Equal("final state: A:TxEnd, B:TxEnd(running)", e.Message);
        }

        [SkippableFact]
        public virtual Task TwoSingleObjectReadWriteTransactions_WriteOverReadVersion()
        {
            var x = RandomTestGrain();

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

        [SkippableFact]
        public virtual Task TwoSingleObjectReadWriteTransactions_WriteOverWrittenVersion()
        {
            var x = RandomTestGrain();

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

        [SkippableFact]
        public virtual Task TwoSingleObjectReadWriteTransactions_WriteOverWrittenCommittedVersion()
        {
            var x = RandomTestGrain();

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

        [SkippableFact]
        public virtual Task TwoSingleObjectReadWriteTransactions_ReadOverwrittenVersion()
        {
            var x = RandomTestGrain();

            return RunTwoTransactions(

                "A", "Read", new ITransactionTestGrain[] { x, x },
                "B", "Read_Add10", new ITransactionTestGrain[] { x, x },


               VersionZeroRemainsAvailableForReading ?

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

        [SkippableFact]
        public virtual Task TwoSingleObjectReadWriteTransactions_ReadOverwrittenCommittedVersion()
        {
            var x = RandomTestGrain();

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

    }
}
