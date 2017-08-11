using Orleans;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GeoBenchmarks.Operations.Implementation
{
    public static class ImplementationSelector
    {
        public static IStorageGrain<TState> GetGrain<TState>(GrainImplementations Implementation, IGrainFactory grainFactory, string key)
        {

            
            switch (Implementation)
            {
                case GrainImplementations.Grain:
                    {
                        return grainFactory.GetGrain<IStateGrain<TState>>(key);
                    }
                case GrainImplementations.JournaledGrain:
                    {
                        return grainFactory.GetGrain<IJournaledStateGrain<TState>>(key);
                    }
                case GrainImplementations.TransactionalJournaledState:
                    {
                        if (!Common.RuntimeConfiguration.Instance.UsePerGrainTM)
                            return grainFactory.GetGrain<ITransactionalJournaledStateGrain<TState>>(key);
                        else
                            return grainFactory.GetGrain<ITransactionalJournaledStateGrain2<TState>>(key);
                    }
                case GrainImplementations.TransactionalState:
                    {
                        if (!Common.RuntimeConfiguration.Instance.UsePerGrainTM)
                            return grainFactory.GetGrain<ITransactionalStateGrain<TState>>(key);
                        else
                            throw new NotImplementedException();
                    }
                default:
                    throw new ArgumentException(nameof(Implementation));
            }
        }
    }
}
