using Orleans;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GeoBenchmarks.Operations.Implementation
{
    internal static class ImplementationSelector
    {
        internal static IStorageGrain<TState> GetGrain<TState>(Context context, IStorageOperation<TState> op)
        {
            var bucketer = context.Settings.Bucketer ?? DefaultBucketer.Instance;

            switch (context.Settings.Implementation)
            {
                case GrainImplementations.Grain:
                    {
                        if (bucketer.UseBucketFor<TState>(op.Key, out var bucket))
                            return context.GrainFactory.GetGrain<IStateGrainBucket<TState>>(bucket);
                        else
                            return context.GrainFactory.GetGrain<IStateGrain<TState>>(op.Key);
                    }
                case GrainImplementations.JournaledGrain:
                    {
                        if (bucketer.UseBucketFor<TState>(op.Key, out var bucket))
                            throw new NotImplementedException();
                        else
                            return context.GrainFactory.GetGrain<IJournaledStateGrain<TState>>(op.Key);
                    }
                case GrainImplementations.TransactionalJournaledState:
                    {
                        if (!Common.RuntimeConfiguration.Instance.UsePerGrainTM)
                        {
                            if (bucketer.UseBucketFor<TState>(op.Key, out var bucket))
                                return context.GrainFactory.GetGrain<ITransactionalJournaledStateGrainBucket<TState>>(bucket);
                            else
                                return context.GrainFactory.GetGrain<ITransactionalJournaledStateGrain<TState>>(op.Key);
                        }
                        else
                        {
                            if (bucketer.UseBucketFor<TState>(op.Key, out var bucket))
                                return context.GrainFactory.GetGrain<ITransactionalJournaledStateGrain2Bucket<TState>>(bucket);
                            else
                                return context.GrainFactory.GetGrain<ITransactionalJournaledStateGrain2<TState>>(op.Key);
                        }
                    }
                case GrainImplementations.TransactionalState:
                    {
                        if (!Common.RuntimeConfiguration.Instance.UsePerGrainTM)
                        {
                            if (bucketer.UseBucketFor<TState>(op.Key, out var bucket))
                                throw new NotImplementedException();
                            else
                                return context.GrainFactory.GetGrain<ITransactionalStateGrain<TState>>(op.Key);
                        }
                        else
                            throw new NotImplementedException();
                    }
                default:
                    throw new NotImplementedException();
            }
        }
    }

    [Serializable]
    internal class DefaultBucketer : IBucketer
    {
        internal static DefaultBucketer Instance = new DefaultBucketer();

        public bool UseBucketFor<Type>(string Key, out string Bucket)
        {
            Bucket = null;
            return false;
        }
    }



}
