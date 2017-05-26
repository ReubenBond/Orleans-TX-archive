using Microsoft.Extensions.DependencyInjection;
using Orleans.Runtime.Configuration;
using Orleans.TestingHost;
using System;
using System.Threading.Tasks;
using TestExtensions;
using Xunit;

namespace Tester.Facets
{
    public class StorageFacetTests : TestClusterPerTest
    {
        public override TestCluster CreateTestCluster()
        {
            var options = new TestClusterOptions();
            options.ClusterConfiguration.UseStartupType<TestStartup>();
            return new TestCluster(options);
        }

        [Fact, TestCategory("BVT"), TestCategory("Functional"), TestCategory("Facet")]
        public async Task UserFacetHappyPath()
        {
            IStorageFacetGrain grain = this.GrainFactory.GetGrain<IStorageFacetGrain>(0);
            string[] names = await grain.GetNames();
            Assert.Equal(2, names.Length);
            Assert.Equal("FirstState", names[0]);
            Assert.Equal("second", names[1]);
        }

        [Fact, TestCategory("BVT"), TestCategory("Functional"), TestCategory("Facet")]
        public async Task GetExtendedInfoFromFacets()
        {
            IStorageFacetGrain grain = this.GrainFactory.GetGrain<IStorageFacetGrain>(0);
            string[] info = await grain.GetExtendedInfo();
            Assert.Equal(2, info.Length);
            Assert.Equal("Blob:FirstState", info[0]);
            Assert.Equal("Table:second", info[1]);
        }

        private class TestStartup
        {
            public IServiceProvider ConfigureServices(IServiceCollection services)
            {
                services.AddSingleton<StorageFacetFactory>();
                services.AddTransient<IStorageFacet, AttributedStorageFacet>();
                return services.BuildServiceProvider();
            }
        }
    }
}
