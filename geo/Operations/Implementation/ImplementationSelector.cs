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
        internal static IStorageGrain<TState> GetGrain<TState>(Context context, IStorageOperation<TState> op) where TState:class
        {
            var bucketer = context.Settings.Bucketer ?? NeverBucketer.Instance;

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
                                return context.GrainFactory.GetGrain<ITransactionalStateGrainBucket<TState>>(bucket);
                            else
                                return context.GrainFactory.GetGrain<ITransactionalStateGrain<TState>>(op.Key);
                        }
                        else
                        {
                            if (bucketer.UseBucketFor<TState>(op.Key, out var bucket))
                                throw new NotImplementedException();
                            else
                                return context.GrainFactory.GetGrain<ITransactionalStateGrain2<TState>>(op.Key);
                        }
                    }
                default:
                    throw new NotImplementedException();
            }
        }

        
        internal static IValueStorageGrain<TState> GetValueGrain<TState>(Context context, IStorageOperation<TState> op) where TState: struct
        {
            var bucketer = context.Settings.Bucketer ?? NeverBucketer.Instance;

            switch (context.Settings.Implementation)
            {
                case GrainImplementations.Grain:
                    {
                        if (bucketer.UseBucketFor<TState>(op.Key, out var bucket))
                            return context.GrainFactory.GetGrain<IValueStateGrainBucket<TState>>(bucket);
                        else
                            return context.GrainFactory.GetGrain<IValueStateGrain<TState>>(op.Key);
                    }
                case GrainImplementations.JournaledGrain:
                    {
                        if (bucketer.UseBucketFor<TState>(op.Key, out var bucket))
                            throw new NotImplementedException();
                        else
                            return context.GrainFactory.GetGrain<IValueJournaledStateGrain<TState>>(op.Key);
                    }
                case GrainImplementations.TransactionalJournaledState:
                    {
                        if (!Common.RuntimeConfiguration.Instance.UsePerGrainTM)
                        {
                            if (bucketer.UseBucketFor<TState>(op.Key, out var bucket))
                                return context.GrainFactory.GetGrain<IValueTransactionalJournaledStateGrainBucket<TState>>(bucket);
                            else
                                return context.GrainFactory.GetGrain<IValueTransactionalJournaledStateGrain<TState>>(op.Key);
                        }
                        else
                        {
                            if (bucketer.UseBucketFor<TState>(op.Key, out var bucket))
                                return context.GrainFactory.GetGrain<IValueTransactionalJournaledStateGrain2Bucket<TState>>(bucket);
                            else
                                return context.GrainFactory.GetGrain<IValueTransactionalJournaledStateGrain2<TState>>(op.Key);
                        }
                    }
                case GrainImplementations.TransactionalState:
                    {
                        if (!Common.RuntimeConfiguration.Instance.UsePerGrainTM)
                        {
                            if (bucketer.UseBucketFor<TState>(op.Key, out var bucket))
                                return context.GrainFactory.GetGrain<IValueTransactionalStateGrainBucket<TState>>(bucket);
                            else
                                return context.GrainFactory.GetGrain<IValueTransactionalStateGrain<TState>>(op.Key);
                        }
                        else
                        {
                            if (bucketer.UseBucketFor<TState>(op.Key, out var bucket))
                                return context.GrainFactory.GetGrain<IValueTransactionalStateGrain2Bucket<TState>>(op.Key);
                            else
                                return context.GrainFactory.GetGrain<IValueTransactionalStateGrain2<TState>>(op.Key);
                        }
                    }
                default:
                    throw new NotImplementedException();
            }
        }

        internal static IQueueGrain GetQueueGrain(Context context, string name) 
        {
            switch (context.Settings.Implementation)
            {
                case GrainImplementations.Grain:
                    {
                        throw new NotImplementedException();
                    }
                case GrainImplementations.JournaledGrain:
                    {
                        throw new NotImplementedException();
                    }
                case GrainImplementations.TransactionalJournaledState:
                    {
                        if (!Common.RuntimeConfiguration.Instance.UsePerGrainTM)
                        {
                            throw new NotImplementedException();
                        }
                        else
                        {
                            return context.GrainFactory.GetGrain<ITransactionalJournaledStateQueue2>(name);
                        }
                    }
                case GrainImplementations.TransactionalState:
                    {
                        throw new NotImplementedException();
                    }
                default:
                    throw new NotImplementedException();
            }
        }
    }

    [Serializable]
    internal class NeverBucketer : IBucketer
    {
        internal static NeverBucketer Instance = new NeverBucketer();

        public bool UseBucketFor<Type>(string Key, out string Bucket)
        {
            Bucket = null;
            return false;
        }
    }
    


}
