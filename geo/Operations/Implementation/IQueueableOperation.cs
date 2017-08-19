using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GeoBenchmarks.Operations
{
    public interface IQueueableOperation
    {
        /// <summary>
        /// The ability to directly invoke the queueable ooperation in a particular grain context.
        /// </summary>
        /// <param name="context"></param>
        void Invoke(IContext context);
    }
}
