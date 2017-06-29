using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Operations.Implementation;

namespace Operations
{
    public abstract class ComposedOperation<TReturn> : Operation<TReturn>
    {
        /// <summary>
        /// Suclasses must define how to execute this operation as a composition of other operations.
        /// </summary>
        /// <returns></returns>
        public abstract Task<TReturn> Execute();

        /// <inheritdoc/>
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
