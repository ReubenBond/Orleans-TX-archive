using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using System.Text;
using System.Threading.Tasks;

namespace Orleans.Transactions
{
    /// <summary>
    /// Signifies that the runtime is unable to determine whether a transaction
    /// has committed.
    /// </summary>
    [Serializable]
    public class OrleansTransactionInDoubtException : Exception
    {
        public OrleansTransactionInDoubtException() : base("Transaction In Doubt") { }

        public OrleansTransactionInDoubtException(SerializationInfo info, StreamingContext context)
            : base(info, context)
        {
        }
    }

    /// <summary>
    /// Signifies that the executing transaction has aborted.
    /// </summary>
    /// <remarks>
    /// TODO: have subclasses to differentiate between different abort reasons
    /// </remarks>
    [Serializable]
    public class OrleansTransactionAbortedException : Exception
    {
        public OrleansTransactionAbortedException() : base("Transaction Aborted") { }

        public OrleansTransactionAbortedException(SerializationInfo info, StreamingContext context)
            : base(info, context)
        {
        }
    }
}
