using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Orleans;
using Orleans.EventSourcing.Transactions;
using Orleans.Serialization;
using Orleans.Concurrency;
using Orleans.Runtime;

namespace GeoBenchmarks.Operations.Implementation
{

    [Reentrant]
    public class TransactionalJournaledStateQueue2: Grain, ITransactionalJournaledStateQueue2   
    {
        // this is the facet representing the persisted state of this account
        private readonly ITransactionalJournaledState2<QueueState, QueueState.IEvent> store;
        private readonly Logger logger;

        private ITransactionalJournaledStateQueue2 myself {
            get
            {
                if (_myself == null)
                {
                    _myself = GrainFactory.GetGrain<ITransactionalJournaledStateQueue2>(this.GetPrimaryKeyString());
                }
                return _myself;
            }
        }
        private ITransactionalJournaledStateQueue2 _myself;


        //constructor method
        public TransactionalJournaledStateQueue2(
            [TransactionalJournaledState(
                LogConsistencyProviderName = "Default",
                StorageName = "Default"
            )]
            ITransactionalJournaledState2<QueueState, QueueState.IEvent> store,
            Factory<string, Logger> loggerFactory
            )
        {
            this.store = store;
            logger = loggerFactory("Operations");
        }

        public async Task Enqueue(IOperation op, Settings settings)
        {
            var response = await store.PerformUpdate<QueueState.EnqueueResponse>(new QueueState.EnqueueEvent()
            {
                Operation = op,
                Settings = settings
            });

            if (logger.IsVerbose2 || settings.TraceContext != null)
                logger.Verbose($"{settings.TraceContext} TxEnqueue tx={store.CurrentTransactionId} {op.GetType().Name} {this.GetPrimaryKeyString()}.{response.Position}");

            if (response.IsFirst)
            {
                await myself.ScheduleDequeue();
            }
        }

        public Task ScheduleDequeue()
        {
            // TODO think about exception handling, retries, etc.
            // TODO add recovery using a reminder
             
            myself.Dequeue().Ignore(); // runs a new, independent transaction that we are not waiting for.

            return Task.CompletedTask;
        }

        
        public async Task Dequeue()
        {
            // dequeue the next entry
            var response = await store.PerformUpdate<QueueState.DequeueResponse>(QueueState.DequeueEvent.Instance);

            if (logger.IsVerbose2 || response.Dequeued.Settings.TraceContext != null)
                logger.Verbose($"{response.Dequeued.Settings.TraceContext} TxDequeue tx={store.CurrentTransactionId} {response.Dequeued.Operation.GetType().Name} {this.GetPrimaryKeyString()}.{response.Position}");

            // If there are more items in the queue, then schedule another dequeue.
            if (!response.IsLast)
            {
                await myself.ScheduleDequeue();
            }

            var context = new Context()
            {
                IsClient = false,
                CurrentMode = ExecutionMode.Serializable,
                GrainFactory = this.GrainFactory,
                Settings = response.Dequeued.Settings
            };

            dynamic operation = response.Dequeued.Operation;

            await context.Perform(operation);
        }   
    }
}