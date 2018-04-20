using Orleans;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Operations.Implementation
{
    internal static class ImplementationSelector
    {
        internal static IPartition GetPartition(Context context, IStorageOperation op)
        {
            string partition = GetPartitionKey(context.Settings, op);

            if (partition == null)
                throw new InvalidOperationException("partition of storage operation must not be null");

            var modeToUse = context.Settings.StorageMode;

            if (!context.IsClient && partition == context.PartitionKey)
            {
                // we are already in the right place
                if (modeToUse <= context.CurrentMode)
                {
                    // can execute directly
                    return (IPartition) context.Partition;
                }
                else
                {
                    // must go through an Orleans invocation so we can elevate the mode
                    return GetRemoteGrain(context, partition);
                }
            }

            return GetRemoteGrain(context, partition);
        }

        internal static ICoordinator GetCoordinator(Context context, IComposedOperation op, out ExecutionMode modeToUse)
        {
            modeToUse = op.RequiredMode;

            // fall back to the highest mode supported by the selected storage implementation
            if (modeToUse > context.Settings.StorageMode)
                modeToUse = context.Settings.StorageMode;

            string partition = GetPartitionKey(context.Settings, op);

            if (!context.IsClient
                && (partition == null || partition == context.PartitionKey))
            {
                // we are already in the right place
                if (modeToUse <= context.CurrentMode)
                {
                    // can execute directly
                    return context.Partition;
                }
                else
                {
                    // must go through an Orleans invocation so we can elevate the mode
                    return GetRemoteGrain(context, partition);
                }
            }

            if (partition == null)
            {
                return context.GrainFactory.GetGrain<IStatelessCoordinatorGrain>("a");
            }
            else
            {
                return GetRemoteGrain(context, partition);
            }
        }

        public static string GetPartitionKey(Settings settings, dynamic op)
        {
            dynamic partitionOracle = settings.PartitionOracle ?? DefaultPartitionOracle.Instance;
            return partitionOracle.TargetPartition(op);
        }

        private static IPartition GetRemoteGrain(Context context, string partition)
        {
            switch (context.Settings.Implementation)
            {
                case GrainImplementations.Grain:
                    {
                        return context.GrainFactory.GetGrain<IStateGrain>(partition);
                    }
                case GrainImplementations.JournaledGrain:
                    {
                        return context.GrainFactory.GetGrain<IJournaledGrain>(partition);
                    }
                case GrainImplementations.BatchingGrain:
                    {
                        return context.GrainFactory.GetGrain<IBatchingGrain>(partition);
                    }
                case GrainImplementations.TransactionalJournaledState:
                    {
                        if (!GeoBenchmarks.Common.RuntimeConfiguration.Instance.UsePerGrainTM)
                        {
                            throw new NotImplementedException();
                        }
                        else
                        {
                            return context.GrainFactory.GetGrain<ITransactionalJournaledStateGrain2>(partition);
                        }
                    }
                case GrainImplementations.TransactionalState:
                    {
                        if (!GeoBenchmarks.Common.RuntimeConfiguration.Instance.UsePerGrainTM)
                        {
                            throw new NotImplementedException();
                        }
                        else
                        {
                            return context.GrainFactory.GetGrain<ITransactionalStateGrain2>(partition);
                        }
                    }
                default:
                    throw new NotImplementedException();
            }
        }

        internal static IPartition GetQueueGrain(Context context, string name)
        {
            throw new NotImplementedException();
        }
    }
}
