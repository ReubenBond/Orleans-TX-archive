using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Generic
{
    public abstract class StorageOperation<TState> : Operation<TState>
    {
        public abstract string PartitionKey { get; }
        
    }
}
