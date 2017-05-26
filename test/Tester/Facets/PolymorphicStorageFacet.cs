using Orleans.Facet;
using Orleans.Runtime;
using System;
using System.Reflection;
using System.Threading.Tasks;

namespace Tester.Facets
{
    public interface IStorageFacet<TState>
    {
        string Name { get; }

        TState State { get; set; }

        Task SaveAsync();

        string GetExtendedInfo();
    }

    [AttributeUsage(AttributeTargets.Parameter)]
    public class StorageFacetAttribute : Attribute
    {
        public string StateName { get; }
        public string StorageProviderName { get; }

        public StorageFacetAttribute(string storageProviderName = null, string stateName = null)
        {
            this.StorageProviderName = storageProviderName;
            this.StateName = stateName;
        }
    }

    public class AttributedStorageFacet<TState> : IStorageFacet<TState>
    {
        private readonly IStorageFacet<TState> storageFacet;

        public AttributedStorageFacet(StorageFacetFactory<TState> factory, IGrainActivationContext context)
        {
            var parameter = FacetUtilities.BindToConstructorParameter(context, typeof(IStorageFacet<TState>));

            var attribute = parameter.GetCustomAttribute<StorageFacetAttribute>();

            this.storageFacet = factory.Create(attribute?.StorageProviderName, attribute?.StateName ?? parameter.Name);
            var listener = this.storageFacet as IActivationLifeycleListener;
            if (listener != null)
            {
                context.SubscribeToActivation(listener.OnActivateAsync, listener.OnDeactivateAsync);
            }
        }

        // decorate all IStorageFacet methods
        public string Name => storageFacet.Name;
        public TState State { get { return storageFacet.State; } set { storageFacet.State = value; } }
        public Task SaveAsync() => storageFacet.SaveAsync();
        public string GetExtendedInfo() => storageFacet.GetExtendedInfo();
    }

    public class StorageFacetFactory<TState>
    {
        public IStorageFacet<TState> Create(string storageProviderName, string stateName)
        {
            // this would look for registered storage providers, and create the bridge accordingly
            if (storageProviderName.StartsWith("Blob"))
            {
                return new BlobStorageFacet<TState>(stateName);
            }
            else if(storageProviderName.StartsWith("Table"))
            {
                return new TableStorageFacet<TState>(stateName);
            }

            throw new InvalidOperationException($"Provider with name {storageProviderName} not found.");
        }
    }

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
