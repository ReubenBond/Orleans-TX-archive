using Orleans.Concurrency;
using Orleans.Runtime;
using Orleans.Transactions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Orleans.EventSourcing.Transactions
{
    /// <summary>
    /// Events streamed to storage. 
    /// </summary>
   
    public interface ITransactionalStateStorageEvents<TState> where TState : class, new()
    {
   
        void Prepare(long sequenceNumber, Guid transactionId, DateTime timestamp, ITransactionalResource transactionManager, TState state);

        void Read(DateTime timestamp);

        void Cancel(long sequenceNumber);

        void Confirm(long sequenceNumber);

        void Commit(Guid transactionId, DateTime timestamp, List<ITransactionalResource> writeParticipants);

        void Collect(Guid transactionId);          

    }
}
