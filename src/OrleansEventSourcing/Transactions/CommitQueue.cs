using Orleans.Transactions;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Orleans.EventSourcing.Transactions
{


    internal abstract class CommitQueueEntry<E>
    {
        public DateTime TimeStamp;
        public List<E> Events;

        public abstract bool ReadyToBatch { get; }
        public abstract bool IsReadOnly { get; }
        public abstract bool Batchable { get; }
    }

    internal class RemoteCommitEntry<E> : CommitQueueEntry<E>
    {
        public ITransactionalResource TransactionManager;
        public DateTime? LastSent;
        public bool PrepareIsPersisted;
        public TaskCompletionSource<Status> ConfirmationResponsePromise;


        public override bool ReadyToBatch => 
            (ConfirmationResponsePromise != null)           // TM has sent confirm and is waiting for response
            || (Events == null && LastSent.HasValue);       // this participant did not write and finished prepare
        public override bool IsReadOnly => Events == null;
        public override bool Batchable => Events == null;

        public override string ToString()
        {
            return $"RCE pip={PrepareIsPersisted} ls={LastSent.HasValue} ro={IsReadOnly} rtb={ReadyToBatch}";
        }
    }

    internal class LocalCommitEntry<E> : CommitQueueEntry<E>
    {
        public List<ITransactionalResource> WriteParticipants;
        public int WaitCount;
        public DateTime WaitingSince;
        public TaskCompletionSource<Status> Promise;

        public override bool ReadyToBatch => WaitCount == 0;
        public override bool IsReadOnly => false;
        public override bool Batchable => true;

        public override string ToString()
        {
            return $"LCE wc={WaitCount} rtb={ReadyToBatch}";
        }

    }

    internal class ReadEntry<E> : CommitQueueEntry<E>
    {
        public TaskCompletionSource<Status> Promise;

        public override bool ReadyToBatch => true;
        public override bool IsReadOnly => true;
        public override bool Batchable => true;

        public override string ToString()
        {
            return $"RCE";
        }

    }



    internal struct CommitQueue<E>
    {
        private CommitQueueEntry<E>[] buffer;
        private int count;
        private int pos;

        private const int defaultCapacity = 8;

        public int Count { get { return count; } }

        // Indexer to provide read/write access to the file.
        public CommitQueueEntry<E> this[int index]
        {
            get
            {
                 if (index < 0 || index > (count - 1)) 
                    throw new ArgumentOutOfRangeException(nameof(index));

                return buffer[(pos + index) % buffer.Length];
            }
        }

        public IEnumerable<CommitQueueEntry<E>> Elements
        {
            get
            {
                if (buffer != null)
                {
                    for (int i = 0; i < count; i++)
                        yield return buffer[(pos + i) % buffer.Length];
                }
            }
        }

        public void Add(CommitQueueEntry<E> entry)
        {
            // ensure we have room
            if (buffer == null)
            {
                buffer = new CommitQueueEntry<E>[defaultCapacity];
            }
            else if (count == buffer.Length)
            {
                var newbuffer = new CommitQueueEntry<E>[buffer.Length * 2];
                Array.Copy(buffer, pos, newbuffer, 0, buffer.Length - pos);
                Array.Copy(buffer, 0, newbuffer, buffer.Length - pos, pos);
                buffer = newbuffer;
                pos = 0;
            }

            if (count > 0 && buffer[(pos + count - 1) % buffer.Length].TimeStamp >= entry.TimeStamp)
                throw new ArgumentException("elements must be added in timestamp order", nameof(entry));

            // add the element
            buffer[(pos + count) % buffer.Length] = entry;
            count++;
        }

        public void Clear()
        {
            for (int i = 0; i < count; i++)
                buffer[(pos + i) % buffer.Length] = null;
            count = 0;
            pos = 0;
        }

        public void RemoveFromFront(int howMany)
        {
            if (howMany > 0 && (buffer == null || howMany > count))
                throw new ArgumentException("cannot remove more elements than are in the queue", nameof(howMany));

            // clear entries so they can ge GCd
            for (int i = 0; i < howMany; i++)
                buffer[(pos + i) % buffer.Length] = null;

            pos = (pos + howMany) % buffer.Length;

            count -= howMany;
        }

        public void RemoveFromBack(int howMany)
        {
            if (howMany > 0 && (buffer == null || howMany > count))
                throw new ArgumentException("cannot remove more elements than are in the queue", nameof(howMany));

            // clear entries so they can ge GCd
            for (int i = 0; i < howMany; i++)
                buffer[(pos + count - i - 1) % buffer.Length] = null;

            count -= howMany;
        }

        public int Find(DateTime key)
        {
            // do a binary search
            int left = 0;
            int right = count;
            while (left < right)
            {
                int mid = (left + right) / 2;
                var midkey = buffer[(pos + mid) % buffer.Length].TimeStamp;
                if (midkey < key)
                {
                    left = mid + 1;
                    continue;
                }
                else if (midkey > key)
                {
                    right = mid;
                    continue;
                }
                else
                {
                    return mid;
                }
            }

            return NotFound;
        }

        private const int NotFound = -1;
    }
}
