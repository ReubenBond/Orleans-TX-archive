using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.WindowsAzure.Storage.Table;
using Orleans;
using Orleans.AzureUtils;
using Orleans.EventSourcing.Transactions;
using Orleans.Runtime;
using Orleans.Runtime.Configuration;
using Orleans.Serialization;

/*
namespace Tester.TransactionsTests.Azure
{
    public class TransactionalStateStorageEntity : TableEntity
    {
        private enum Contents
        {
            Committed,
            Pending,
        }
        public int Content { get; set; }
        public bool IsCommitted => Content == (int)Contents.Committed;

        // used by both
        public byte[] Bytes { get; set; }


        // committed

        public string Metadata { get; set; }

        public static TransactionalStateStorageEntity CreateFromCommitted<S>(SerializationManager serializationManager,
            string partitionKey, S committedState)
            where S : class, new()
        {
            return new TransactionalStateStorageEntity
            {
                PartitionKey = partitionKey,
                RowKey = "State",
                Content = (int)Contents.Committed,
                Bytes = serializationManager.SerializeToByteArray(state)
            };
        }


        // pending 

        public long SequenceId { get; set; }

        public static TransactionalStateStorageEntity CreateFromPending<S>(SerializationManager serializationManager,
            string partitionKey, PendingTransactionState<S> pending)
            where S : class, new()
        {
            return new TransactionalStateStorageEntity
            {
                PartitionKey = partitionKey,
                RowKey = pending.SequenceId.ToString(),
                SequenceId = pending.SequenceId,
                Content = (int)Contents.Pending,
                Bytes = serializationManager.SerializeToByteArray(pending)
            };
        }

        public void SetState<S>(SerializationManager serializationManager, S state, string metadata)
            where S : class, new()
        {
            this.Content = (int)Contents.Committed;
            this.Bytes = serializationManager.SerializeToByteArray(state);
            this.Metadata = metadata;
        }

        public S Get<S>(SerializationManager serializationManager)
        {
            return serializationManager.DeserializeFromByteArray<S>(this.Bytes);
        }
    }

    public class AzureTableTransactionalStateStorage<S, E> : ICustomTransactionalStorage<S, E>
        where S : class, new()
        where E : class
    {
        const string TableName = "TestCustomTransactionalStorageTable";
        private readonly Dictionary<long, TransactionalStateStorageEntity> pending;
        private readonly AzureTableDataManager<TransactionalStateStorageEntity> storageManager;
        private readonly SerializationManager serializationManager;
        private TransactionalStateStorageEntity committedEntity;
        private string partitionKey;
        private Logger logger;

        public AzureTableTransactionalStateStorage(GlobalConfiguration config, SerializationManager serializationManager)
        {
            this.storageManager = new AzureTableDataManager<TransactionalStateStorageEntity>(TableName, config.DataConnectionString);
            this.serializationManager = serializationManager;
            this.pending = new Dictionary<long, TransactionalStateStorageEntity>();
        }

        public async Task Initialize(Grain grain, string stateName, Action<S, E> applicationFunction)
        {
            this.logger = grain.Runtime.GetLogger(GetType().Name);
            this.partitionKey = StoredName(grain, stateName);
            await this.storageManager.InitTableAsync();
        }

        public async Task<TransactionalStorageLoadResponse<S, E>> Load()
        {
            this.logger.Verbose("LoadInternal");
            IEnumerable<Tuple<TransactionalStateStorageEntity, string>> entities = await storageManager.ReadAllTableEntriesForPartitionAsync(this.partitionKey);
            foreach (Tuple<TransactionalStateStorageEntity, string> tuple in entities)
            {
                if (tuple.Item1.IsCommitted)
                {
                    this.committedEntity = tuple.Item1;
                }
                else
                {
                    this.pending[tuple.Item1.SequenceId] = tuple.Item1;
                }
            }
            if (this.committedEntity == null)
            {
                this.committedEntity = TransactionalStateStorageEntity.CreateFromCommitted(this.serializationManager, this.partitionKey, new S());
            }
            return new TransactionalStorageLoadResponse<S, E>
            {
                ETag = this.committedEntity.ETag,
                StableState = this.committedEntity.Get<S>(this.serializationManager),
                JsonMetaData = this.committedEntity.Metadata,
                PreparedEvents = this.pending.Values.ToList(), kvp => kvp.Value.Get<E>(serializationManager))
            };
        }

        public async Task<string> UpdateStorage(string expectedETag, string jsonMetaData,
            Dictionary<string, E> prepare, List<string> confirm, HashSet<string> cancel)
        {
            this.logger.Verbose("UpdateStorageInternal");
            var batchOperation = new TableBatchOperation();

            var prepareAndConfirm = prepare.Keys.Intersect(confirm).ToHashSet();

            foreach (var kvp in prepare)
            {
                var entity = CustomTransactionalStorageEntity.CreateFromEvent(this.serializationManager, this.partitionKey, kvp.Key, kvp.Value);
                pending.Add(kvp.Key, entity);
                if (!prepareAndConfirm.Contains(kvp.Key))
                {
                    batchOperation.Insert(entity);
                }
                this.logger.Verbose($"Prepare {kvp.Key}");
            }

            foreach (var c in cancel)
            {
                CustomTransactionalStorageEntity entity = pending[c];
                pending.Remove(c);
                batchOperation.Delete(entity);
                this.logger.Verbose($"Cancel {c}");
            }

            S state = this.committedEntity.Get<S>(this.serializationManager);
            foreach (var c in confirm)
            {
                CustomTransactionalStorageEntity entity = pending[c];
                pending.Remove(c);
                if (!prepareAndConfirm.Contains(c))
                {
                    batchOperation.Delete(entity);
                }
                this.logger.Verbose($"Confirm {c}");
            }
            this.committedEntity.SetState(this.serializationManager, state, jsonMetaData);
            if (string.IsNullOrEmpty(this.committedEntity.ETag))
            {
                batchOperation.Insert(this.committedEntity);
            }
            else
            {
                batchOperation.Replace(this.committedEntity);
            }
            try
            {
                await this.storageManager.PerformBatchOperation(batchOperation);
                this.logger.Verbose($"Updated {this.committedEntity.ETag}");
            }
            catch (Exception ex)
            {
                this.logger.Verbose($"Update failed {ex}");
                throw;
            }

            return this.committedEntity.ETag;
        }

        private string StoredName(Grain grain, string stateName)
        {
            return AzureStorageUtils.SanitizeTableProperty($"{grain.IdentityString}-{stateName}");
        }
    }
}
*/