using Orleans.GrainDirectory;
using Orleans.LogConsistency;
using Orleans.Runtime.Configuration;
using Orleans.Runtime.MultiClusterNetwork;
using Orleans.Serialization;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Orleans.Runtime.LogConsistency
{

    /// <summary>
    /// A factory for protocol services.
    /// </summary>
    public interface IProtocolServicesFactory
    {
        /// <summary>
        /// Create a log-consistency protocol services object for a particular grain.
        /// </summary>
        ILogConsistencyProtocolServices Create(Grain grain, Logger log, string logIdentity, IMultiClusterRegistrationStrategy mcStrategy);

        /// <summary>
        /// Create a log-consistency protocol services object for a particular grain.
        /// </summary>
        ILogConsistencyProtocolServices Create(Grain grain, Logger log, string logIdentity);
    }

    /// <summary>
    /// An implementation of the factory for protocol services. 
    /// </summary>
    internal class ProtocolServicesFactory : IProtocolServicesFactory
    {
        Factory<string, Logger> logFactory;
        SerializationManager serializationManager;
        IServiceProvider serviceProvider;
        IInternalGrainFactory grainFactory;
        GlobalConfiguration globalConfig;
        IMultiClusterOracle multiClusterOracle;
        MultiClusterRegistrationStrategyManager multiClusterRegistrationStrategyManager;

        public ProtocolServicesFactory( 
            Factory< string, Logger > logFactory,
            SerializationManager serializationManager,
            IServiceProvider serviceProvider,
            IInternalGrainFactory grainFactory,
            GlobalConfiguration globalConfig,
            IMultiClusterOracle multiClusterOracle,
            MultiClusterRegistrationStrategyManager multiClusterRegistrationStrategyManager
        )
        {
            this.logFactory = logFactory;
            this.serializationManager = serializationManager;
            this.serviceProvider = serviceProvider;
            this.grainFactory = grainFactory;
            this.globalConfig = globalConfig;
            this.multiClusterOracle = multiClusterOracle;
            this.multiClusterRegistrationStrategyManager = multiClusterRegistrationStrategyManager;
        }
       
        public ILogConsistencyProtocolServices Create(Grain grain, Logger log, string logIdentity, IMultiClusterRegistrationStrategy mcStrategy)
        {
            return new ProtocolServices(grain, mcStrategy, serializationManager, serviceProvider,
                grainFactory, globalConfig, multiClusterOracle, log, logIdentity);
        }

        public ILogConsistencyProtocolServices Create(Grain grain, Logger log, string logIdentity)
        {
            var mcStrategy = multiClusterRegistrationStrategyManager.GetMultiClusterRegistrationStrategy(grain.GetType());
            return Create(grain, log, logIdentity, mcStrategy);
        }
    }
}
