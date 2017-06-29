using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Operations
{
    public abstract class ComposedOperation<TReturn> : Operation<TReturn>
    {
        public abstract Task<TReturn> Execute();

        public sealed override Task<TReturn> Invoke()
        {
            if (! IsTransactional && ! StaticHelper.OnClient)
            {
                return Execute();
            }

            var coordinator = StaticHelper.GetGrainFactory().GetGrain<IGenericCoordinatorGrain>(0);

            if (IsTransactional)
            {
                return coordinator.Transactionally(this);
            }
            else 
            {
                return coordinator.NonTransactionally(this);
            }
        }
    }
}
