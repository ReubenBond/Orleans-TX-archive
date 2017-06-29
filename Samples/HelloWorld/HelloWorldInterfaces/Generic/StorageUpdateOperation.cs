using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Operations
{
    public abstract class StorageUpdateOperation<TState, TReturn> : StorageOperation<TReturn>, IUpdate<TState>
    {
        public abstract TReturn Update(TState state);

        public sealed override Task<TReturn> Invoke()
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
        public void ApplyTo(TState state)
        {
            Update(state);
        }
    }

    public interface IUpdate<TState>
    {
        void ApplyTo(TState state); 
    }

}
