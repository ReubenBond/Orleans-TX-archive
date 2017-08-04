
using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Orleans.Runtime
{
    /// <summary>
    /// Collection of services that can be disambiguated by key
    /// </summary>
    public interface IKeyedServiceCollection<in TKey, out TService>
        where TService : class
    {
        TService GetService(TKey key);
    }

    public interface IKeyedService<TKey, out TService> : IEquatable<TKey>
    {
        TService GetService();
    }

    public class KeyedService<TKey, TService, TInstance> : IKeyedService<TKey, TService>
            where TInstance : TService
    {
        private readonly IServiceProvider services;
        private readonly TKey key;

        public KeyedService(TKey key, IServiceProvider services)
        {
            this.key = key;
            this.services = services;
        }

        public TService GetService() => services.GetService<TInstance>();

        public bool Equals(TKey other)
        {
            return Equals(key, other);
        }
    }

    public class KeyedServiceCollection<TKey, TService> : IKeyedServiceCollection<TKey, TService>
        where TService : class
    {
        private readonly List<IKeyedService<TKey, TService>> keyedServices;

        public KeyedServiceCollection(IServiceProvider services)
        {
            this.keyedServices = services.GetServices<IKeyedService<TKey, TService>>().ToList();
        }

        public TService GetService(TKey key)
        {
            return this.keyedServices.FirstOrDefault(s => s.Equals(key))?.GetService();
        }
    }

    public static class KeyedServiceExtensions
    {
#region Keyed services
        /// <summary>
        /// Acquire a service by key.
        /// </summary>
        public static TService GetServiceByKey<TKey, TService>(this IServiceProvider services, TKey key)
            where TService : class
        {
            IKeyedServiceCollection<TKey, TService> collection = services.GetService<IKeyedServiceCollection<TKey, TService>>();
            return collection?.GetService(key);
        }

        /// <summary>
        /// Register a transient keyed service
        /// </summary>
        public static void AddTransientKeyedService<TKey, TService, TInstance>(this IServiceCollection collection, TKey key)
            where TInstance : class, TService
        {
            collection.TryAddTransient<TInstance>();
            collection.AddSingleton<IKeyedService<TKey, TService>>(sp => new KeyedService<TKey, TService, TInstance>(key, sp));
        }

        /// <summary>
        /// Register a transient keyed service
        /// </summary>
        public static void AddTransientKeyedService<TKey, TService, TInstance>(this IServiceCollection collection, TKey key, Func<IServiceProvider, TInstance> implementationFactory)
            where TInstance : class, TService
        {
            collection.AddTransient<TInstance>(implementationFactory);
            collection.AddSingleton<IKeyedService<TKey, TService>>(sp => new KeyedService<TKey, TService, TInstance>(key, sp));
        }

#endregion
#region Named services

        /// <summary>
        /// Acquire a service by name.
        /// </summary>
        public static TService GetServiceByName<TService>(this IServiceProvider services, string name)
            where TService : class
        {
            return services.GetServiceByKey<string,TService>(name);
        }

        /// <summary>
        /// Register a transient named service
        /// </summary>
        public static void AddTransientNamedService<TService, TInstance>(this IServiceCollection collection, string key)
            where TInstance : class, TService
        {
            collection.AddTransientKeyedService<string,TService,TInstance>(key);
        }

        /// <summary>
        /// Register a transient named service
        /// </summary>
        public static void AddTransientNamedService<TService, TInstance>(this IServiceCollection collection, string key, Func<IServiceProvider, TInstance> implementationFactory)
            where TInstance : class, TService
        {
            collection.AddTransientKeyedService<string, TService, TInstance>(key, implementationFactory);
        }

#endregion
    }
}
