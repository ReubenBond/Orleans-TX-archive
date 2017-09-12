using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GeoBenchmarks.Operations.Implementation
{
    [Serializable]
    internal class UpdateOperationWrapper<TState,TResult> : IUpdateOperation<TState> where TState : class
    {
        public IUpdateOperation<TState, TResult> Operation;

        public string Key => Operation.Key;

        public string Bucket => null;

        public void Execute(TState state)
        {
            Operation.Execute(state);
        }
    }
}
