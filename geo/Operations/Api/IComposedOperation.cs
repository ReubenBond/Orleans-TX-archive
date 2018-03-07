using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Operations
{
   

    public interface IComposedOperation<TResult> : IComposedOperation
    {
        /// <summary>
        /// The definition of this operation. May perform zero or more other operations.
        /// </summary>
        /// <param name="context">The context. Provides Perform method for executing operations.</param>
        Task<TResult> Execute(IContext context);
    }

    public interface IComposedOperation : IOperation
    {      
        /// <summary>
        /// Required execution mode 
        /// </summary>
        ExecutionMode RequiredMode { get; }
    }

}
