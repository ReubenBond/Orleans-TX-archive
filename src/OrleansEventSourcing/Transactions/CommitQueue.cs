using Orleans.Transactions;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Orleans.EventSourcing.Transactions
{

    internal abstract class CommitQueue<E>
    {
        public abstract void Clear();

        public abstract int Count { get; }
        public abstract int BufferSize { get; }

        public abstract bool Contains(TransactionRecord<E> record);

        public abstract bool TryGet(Guid TransactionId, out TransactionRecord<E> record);

        public abstract void Add(TransactionRecord<E> entry, IConflictOracle<E> conflictOracle);

        public abstract IEnumerable<TransactionRecord<E>> Elements { get; }

        public abstract IEnumerable<TransactionRecord<E>> NonPersistedElements { get; }

        public abstract IEnumerable<TransactionRecord<E>> AssembleBatch();

        public abstract void BatchDone(TransactionRecord<E> record);

        public abstract int Trim();

        public abstract IEnumerable<TransactionRecord<E>> CascadingAbort(TransactionRecord<E> record);

    }


    internal interface IConflictOracle<E>
    {
        bool Conflicts(TransactionRecord<E> a, TransactionRecord<E> b);
    }

}
