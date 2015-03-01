using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Orleans.Transactions
{
    /// <summary>
    /// A Pool of pre-allocated CommitRecord objects.
    /// </summary>
    internal class CommitRecordPool
    {
        public static CommitRecord GetRecord()
        {
            CommitRecord r;
            if (!m_pool.TryDequeue(out r))
            {
                // We should have the pool large enough such that we never have to do this
                // TODO: log some warning here since that's not the case
                r = new CommitRecord();
                m_pool.Enqueue(r);
            }
            return r;
        }

        public static void ReturnRecord(CommitRecord r)
        {
            r.Grains.Clear();
            r.LSN = 0;
            r.TransactionId = 0;
            m_pool.Enqueue(r);
        }

        static CommitRecordPool()
        {
            m_pool = new ConcurrentQueue<CommitRecord>();
            for (int i = 0; i < 1000000; i++)
            {
                m_pool.Enqueue(new CommitRecord());
            }
        }

        private static ConcurrentQueue<CommitRecord> m_pool;
    }
}
