using Orleans;
using System;
using Microsoft.Extensions.DependencyInjection;
using Orleans.EventSourcing.Transactions;
using UnitTests.GrainInterfaces;
using Xunit.Abstractions;

namespace Tester.TransactionsTests.Runners
{
    public class TransactionTestRunnerBase
    {
        protected readonly IGrainFactory grainFactory;
        protected readonly ITestOutputHelper output;

        protected TransactionTestRunnerBase(IGrainFactory grainFactory, ITestOutputHelper output)
        {
            this.output = output;
            this.grainFactory = grainFactory;
        }

        protected ITransactionTestGrain RandomTestGrain(string transactionTestGrainClassName)
        {
            return grainFactory.GetGrain<ITransactionTestGrain>(Guid.NewGuid(), transactionTestGrainClassName);
        }
    }
}
