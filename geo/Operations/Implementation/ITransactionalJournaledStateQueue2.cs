using Orleans;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GeoBenchmarks.Operations.Implementation
{
    public interface ITransactionalJournaledStateQueue2 : Orleans.IGrainWithStringKey, IQueueGrain
    {
        [Transaction(TransactionOption.Required)]
        Task Enqueue(IOperation op, Settings settings);

        [Transaction(TransactionOption.NotSupported)]
        Task ScheduleDequeue();

        [Transaction(TransactionOption.Required)]
        Task Dequeue();
    }
}
