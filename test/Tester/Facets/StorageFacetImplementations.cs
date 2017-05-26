using Orleans.Facet;
using Orleans.Runtime;
using System;
using System.Threading.Tasks;

namespace Tester.Facets
{
    public class BlobStorageFacet<TState> : IStorageFacet<TState>
    {
        public BlobStorageFacet(string name)
        {
            this.Name = name;
        }

        public string Name { get; }
        public TState State { get; set; }

        public Task SaveAsync()
        {
            Console.WriteLine($"I, {this.GetType().FullName}, did something to state with name {this.Name}");
            return Task.CompletedTask;
        }

        public string GetExtendedInfo()
        {
            return $"Blob:{this.Name}";
        }
    }

    public class TableStorageFacet<TState> : IStorageFacet<TState>, IActivationLifeycleListener
    {
        private bool activateCalled;

        public TableStorageFacet(string name)
        {
            this.Name = name;
        }

        public string Name { get; }
        public TState State { get; set; }

        public Task SaveAsync()
        {
            Console.WriteLine($"I, {this.GetType().FullName}, did something to state with name {this.Name}");
            return Task.CompletedTask;
        }

        public string GetExtendedInfo()
        {
            return $"Table:{this.Name}-ActivateCalled:{this.activateCalled}";
        }

        public Task OnActivateAsync(IGrainActivationContext context)
        {
            this.activateCalled = true;
            return Task.CompletedTask;
        }

        public Task OnDeactivateAsync(IGrainActivationContext context)
        {
            return Task.CompletedTask;
        }
    }
}
