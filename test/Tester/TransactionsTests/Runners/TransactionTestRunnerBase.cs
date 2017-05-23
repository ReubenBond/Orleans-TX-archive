using Orleans;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnitTests.GrainInterfaces;
using Xunit.Abstractions;

namespace Tester.TransactionsTests
{
    public class TransactionTestRunnerBase
    {
        protected readonly IGrainFactory grainFactory;
        protected readonly ITestOutputHelper output;
        protected readonly string transactionTestGrainClassName;

        protected TransactionTestRunnerBase(IGrainFactory grainFactory, ITestOutputHelper output, string transactionTestGrainClassName = null)
        {
            this.output = output;
            this.grainFactory = grainFactory;
            this.transactionTestGrainClassName = transactionTestGrainClassName ?? typeof(UnitTests.Grains.SingleStateTransactionalGrain).FullName;
        }

        protected ITransactionTestGrain RandomTestGrain()
        {
            return grainFactory.GetGrain<ITransactionTestGrain>(Guid.NewGuid(), transactionTestGrainClassName);
        }
 

    }
}
