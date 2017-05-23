using Microsoft.Extensions.DependencyInjection;
using Orleans.EventSourcing.Transactions;
using Orleans.LogConsistency;
using Orleans.Runtime.Configuration;
using Orleans.TestingHost;
using Orleans.Transactions;
using System;
using Test.TransactionsTests;
using TestExtensions;
using Xunit;
using Xunit.Abstractions;

namespace Tester.TransactionsTests
{
    [TestCategory("BVT"), TestCategory("Transactions")]
    public class ConcurrentTransactionsCustomStorageTests : ConcurrentTransactionsTestRunner, IClassFixture<GoldenPathTransactionCustomStorageTests.Fixture>
    {
      
        public ConcurrentTransactionsCustomStorageTests(GoldenPathTransactionCustomStorageTests.Fixture fixture, ITestOutputHelper output)
            : base(fixture.GrainFactory, output, typeof(UnitTests.Grains.JournaledStateTransactionalGrainCustomStorage).FullName)
        {
        }

        protected override bool VersionZeroRemainsAvailableForReading => true;
    }
}
