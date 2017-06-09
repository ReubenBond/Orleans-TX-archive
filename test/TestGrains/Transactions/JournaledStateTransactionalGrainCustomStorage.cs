using Orleans;
using Orleans.Concurrency;
using Orleans.EventSourcing.Transactions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Test.TransactionsTests;
using UnitTests.GrainInterfaces;

namespace UnitTests.Grains
{
    [Reentrant]
    public class JournaledStateTransactionalGrainCustomStorage : JournaledStateTransactionalGrain, ITransactionTestGrain,

       // very simple temporary solution : grain implements the storage API directly 
       // we should replace this with some appropriate configuration scheme
       ICustomTransactionalStorage<JournaledGrainData, IJournaledGrainDataEvent>

    {
        private readonly ITransactionalJournaledState<JournaledGrainData, IJournaledGrainDataEvent> data;

        // override the constructor to change the configuration parameters
        public JournaledStateTransactionalGrainCustomStorage(
            [TransactionalJournaledState(
                LogConsistencyProviderName = TransactionTestConstants.CustomStorageLogConsistency
            )]
            ITransactionalJournaledState<JournaledGrainData, IJournaledGrainDataEvent> data)
             : base(data)
        {
        }

        // for testing purposes we are faking this custom transactional storage provider using a grain
        // that has the same GUID key

        private ICustomTransactionalStorageGrain<JournaledGrainData, IJournaledGrainDataEvent> MyStorageGrain()
        {
            return GrainFactory.GetGrain<ICustomTransactionalStorageGrain<JournaledGrainData, IJournaledGrainDataEvent>>(this.GetPrimaryKey());
        }

        Task<TransactionalStorageLoadResponse<JournaledGrainData, IJournaledGrainDataEvent>> ICustomTransactionalStorage<JournaledGrainData, IJournaledGrainDataEvent>.Load()
        {
            return MyStorageGrain().Load();
        }

        public Task<string> UpdateStorage(string expectedETag, string jsonMetaData, Dictionary<string, IJournaledGrainDataEvent> prepare, List<string> confirm, HashSet<string> cancel)
        {
            return MyStorageGrain().UpdateStorage(expectedETag, jsonMetaData, prepare, confirm, cancel);
        }
    }
}
