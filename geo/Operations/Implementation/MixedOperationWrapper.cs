using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GeoBenchmarks.Operations.Implementation
{
    [Serializable]
    internal class MixedOperationWrapper<TState,TReturn> : IUpdateOperation<TState>
    {
        public IMixedOperation<TState, TReturn> Operation;

        public string Key => Operation.Key;

        public void Execute(TState state)
        {
            Operation.Execute(state);
        }

        public async Task Invoke(IContext context)
        {
            await context.Perform(this);
        }
    }
}
