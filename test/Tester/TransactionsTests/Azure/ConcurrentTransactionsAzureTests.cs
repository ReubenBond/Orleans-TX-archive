using System;
using Orleans.Runtime.Configuration;
using Orleans.TestingHost;
using Orleans.Transactions;
using Test.TransactionsTests;
using TestExtensions;
using Xunit;
using Xunit.Abstractions;

namespace Tester.TransactionsTests
{
    [TestCategory("BVT"), TestCategory("Transactions")]
    public class ConcurrentTransactionsAzureTests : ConcurrentTransactionsTestRunner, IClassFixture<GoldenPathTransactionAzureTests.Fixture>
    {
         
        public ConcurrentTransactionsAzureTests(GoldenPathTransactionAzureTests.Fixture fixture, ITestOutputHelper output)
            : base(fixture.GrainFactory, output)
        {
        }

        protected override bool VersionZeroRemainsAvailableForReading => false;
    }
}
