using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Operations
{
    public abstract class Operation<TReturn>
    {
        public abstract Task<TReturn> Invoke();

        public abstract bool IsTransactional { get; }
    }
}
