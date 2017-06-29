using Orleans;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Operations.Implementation;

namespace Operations
{
    public abstract class StorageReadOperation<TState, TReturn> : StorageOperation<TReturn>
    {
        public abstract TReturn Read(TState state);

        public override Task<TReturn> Invoke()
        {
            if (IsTransactional)
            {
                return (StaticHelper.GetGrainFactory().GetGrain<IGenericTxStorageGrain<TState>>(PartitionKey)).Read(this);
            }
            else
            {
                return (StaticHelper.GetGrainFactory().GetGrain<IGenericStorageGrain<TState>>(PartitionKey)).Read(this);
            }
        }
    }
}
