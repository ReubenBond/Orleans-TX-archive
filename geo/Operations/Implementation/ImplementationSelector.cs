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

            if (!context.IsClient && partition == context.PartitionKey)
            {
                return context.Partition; // can apply operations directly to local grain
            }

            return GetRemoteGrain(context, partition);
        }

        internal static ICoordinator GetCoordinator(Context context, IComposedOperation op)
        {
            string partition = GetPartitionKey(context.Settings, op);

            if (!context.IsClient
                && (partition == null || partition == context.PartitionKey))
            {
                // we are already in the right place
                if (op.RequiredMode <= context.CurrentMode)
                {
                    // can execute directly
                    return context.Partition;
                }
                else
                {
                    // must go through an Orleans invocation
                    return context.Partition.AsReference<ICoordinator>();
                }
            }

            if (partition == null)
            {
                return context.GrainFactory.GetGrain<IStatelessCoordinatorGrain>("");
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
                        throw new NotImplementedException();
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
