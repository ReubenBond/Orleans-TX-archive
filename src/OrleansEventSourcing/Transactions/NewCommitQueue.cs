using Orleans.Transactions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Orleans.EventSourcing.Transactions
{
    internal class NewCommitQueue<E> : CommitQueue<E>
    {
        private Queue<TransactionRecord<E>> elements = new Queue<TransactionRecord<E>>();
        private int count; // number of non-null queue entries

        public override int Count { get { return count; } }

        public override int BufferSize { get { return elements.Count; } }

        public override IEnumerable<TransactionRecord<E>> Elements
        {
            get
            {
                return elements.Where(e => e.DepCount >= 0);
            }
        }
        public override IEnumerable<TransactionRecord<E>> NonPersistedElements
        {
            get
            {
                return elements.Where(e => e.DepCount >= 0 || e.DepCount == TransactionRecord<E>.InBatch);
            }
        }

        public override bool Contains(TransactionRecord<E> record)
        {
            return record.DepCount >= 0;
        }

        public override void Add(TransactionRecord<E> entry, IConflictOracle<E> conflictOracle)
        {
            entry.DepCount = 0;
            foreach (var r in elements)
            {
                if (r.DepCount >= 0)
                {
                    if (conflictOracle.Conflicts(r, entry))
                    {
                        entry.DepCount++;
                        if (r.Deps == null)
                            r.Deps = new List<TransactionRecord<E>>();
                        r.Deps.Add(entry);
                    }
                }
            }
            elements.Enqueue(entry);
            count++;
        }

        public override void Clear()
        {
            elements.Clear();
            count = 0;
        }

        public override bool TryGet(Guid TransactionId, out TransactionRecord<E> record)
        {
            record = elements.FirstOrDefault(tr => tr.Id == TransactionId && tr.DepCount >= 0);
            return record != null;
        }

        public override IEnumerable<TransactionRecord<E>> AssembleBatch()
        {
            foreach (var x in elements)
            {
                if (x.DepCount == 0)
                {
                    yield return x;

                    if (x.ReadyToBatch)
                    {
                        // mark as added to batch
                        x.DepCount = TransactionRecord<E>.InBatch;
                        count--;

                        // remove dependency count for dependent ones
                        if (x.Deps != null)
                            foreach (var d in x.Deps)
                                if (d.DepCount > 0)
                                    d.DepCount--;
                    }
                }
            }
        }

        public override void BatchDone(TransactionRecord<E> record)
        {
            if (record.DepCount != TransactionRecord<E>.InBatch)
                throw new InvalidOperationException();

            record.DepCount = TransactionRecord<E>.Done;
        }

        public override int Trim()
        {
            int trimmed = 0;
            while (elements.Count > 0 && elements.Peek().DepCount == TransactionRecord<E>.Done)
            {
                elements.Dequeue();
                trimmed++;
            }
            return trimmed;
        }

        public override IEnumerable<TransactionRecord<E>> CascadingAbort(TransactionRecord<E> record)
        {
            if (!Contains(record))
                throw new InvalidOperationException();

            record.DepCount = TransactionRecord<E>.Done;
            count--;

            if (record.Deps != null)
            {
                foreach (var d in record.Deps)
                {
                    if (Contains(d))
                    {
                        yield return d;
                        foreach (var e in CascadingAbort(d))
                            yield return e;
                    }
                }
            }

        }
    }
}
