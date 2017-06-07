using System;

namespace Orleans.Transactions
{
    [Serializable]
    public class TransactionId
    {
        public TransactionId(long transactionId)
        {
            this.transactionId = transactionId;
            this.lockObj = new object();
        }

        public long transactionId { get; private set; }

        private object lockObj;

        public static bool operator <=(TransactionId t1, TransactionId t2)
        {
            return t1.transactionId <= t2.transactionId;
        }

        public static bool operator >=(TransactionId t1, TransactionId t2)
        {
            return t1.transactionId >= t2.transactionId;
        }

        public static bool operator <=(TransactionId t1, long l)
        {
            return t1.transactionId <= l;
        }

        public static bool operator >=(TransactionId t1, long l)
        {
            return t1.transactionId >= l;
        }

        public static bool operator <=(TransactionId t1, int i)
        {
            return t1.transactionId <= i;
        }

        public static bool operator >=(TransactionId t1, int i)
        {
            return t1.transactionId >= i;
        }

        public static bool operator >(TransactionId t1, TransactionId t2)
        {
            return t1.transactionId > t2.transactionId;
        }

        public static bool operator <(TransactionId t1, TransactionId t2)
        {
            return t1.transactionId < t2.transactionId;
        }

        public static bool operator <(TransactionId t1, long l)
        {
            return t1.transactionId < l;
        }

        public static bool operator >(TransactionId t1, long l)
        {
            return t1.transactionId > l;
        }

        public static TransactionId operator +(TransactionId t1, int i)
        {
            return new TransactionId(t1.transactionId + i);
        }

        public static TransactionId operator -(TransactionId t1, int i)
        {
            return new TransactionId(t1.transactionId - i);
        }

        public static TransactionId operator -(TransactionId t1, TransactionId t2)
        {
            return new TransactionId(t1.transactionId - t2.transactionId);
        }

        public static TransactionId operator +(TransactionId t1, long l)
        {
            return new TransactionId(t1.transactionId + l);
        }

        public static bool operator ==(TransactionId t1, int i)
        {
            return t1.transactionId == i;
        }

        public static bool operator !=(TransactionId t1, int i)
        {
            return t1.transactionId != i;
        }

        public static TransactionId Min(TransactionId t1, TransactionId t2)
        {
            if(t1.transactionId <= t2.transactionId)
            {
                return t1;
            }
            else
            {
                return t2;
            }
        }

        public static TransactionId Max(TransactionId t1, TransactionId t2)
        {
            if (t1.transactionId >= t2.transactionId)
            {
                return t1;
            }
            else
            {
                return t2;
            }
        }

        public TransactionId increment()
        {
            lock(lockObj)
            {
                this.transactionId++;
                return this;
            }
        }

        public TransactionId decrement()
        {
            lock (lockObj)
            {
                this.transactionId--;
                return this;
            }
        }

        public TransactionId Clone()
        {
            return new TransactionId(this.transactionId);
        }

        public int CompareTo(TransactionId t)
        {
            return this.transactionId.CompareTo(t.transactionId);
        }
    }
}