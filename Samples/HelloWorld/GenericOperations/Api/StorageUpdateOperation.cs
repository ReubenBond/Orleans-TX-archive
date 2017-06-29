using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Operations.Implementation;

namespace Operations
{
    public abstract class StorageUpdateOperation<TState, TReturn> : StorageOperation<TReturn>, IStorageUpdate<TState>
    {
        public abstract TReturn Update(TState state);

        public override Task<TReturn> Invoke()
        {
            if (IsTransactional)
            {
                return (StaticHelper.GetGrainFactory().GetGrain<IGenericTxStorageGrain<TState>>(PartitionKey)).Update(this);
            }
            else
            {
                return (StaticHelper.GetGrainFactory().GetGrain<IGenericStorageGrain<TState>>(PartitionKey)).Update(this);
            }
        }

        // need version of the update w/o TReturn parameter so it can be called in storage adaptor
        void IStorageUpdate<TState>.ApplyTo(TState state)
        {
            Update(state);
        }
    }


}
