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

namespace Tester.TransactionsTests.Azure
{
    public class CustomTransactionalStorageEntity : TableEntity
    {
        private enum Contents
        {
            State,
            Event,
        }

        public static CustomTransactionalStorageEntity CreateFromEvent<E>(SerializationManager serializationManager,
            string partitionKey, string version, E evnt)
            where E : class
        {
            return new CustomTransactionalStorageEntity
            {
                PartitionKey = partitionKey,
                RowKey = AzureStorageUtils.SanitizeTableProperty(version),
                Version = version,
                Content = (int) Contents.Event,
                Bytes = serializationManager.SerializeToByteArray(evnt)
            };
        }

        public static CustomTransactionalStorageEntity CreateFromState<S>(SerializationManager serializationManager,
            string partitionKey, S state)
            where S : class, new()
        {
            return new CustomTransactionalStorageEntity
            {
                PartitionKey = partitionKey,
                RowKey = "State",
                Content = (int) Contents.State,
                Bytes = serializationManager.SerializeToByteArray(state)
            };
        }

        public void SetState<S>(SerializationManager serializationManager, S state, string metadata)
            where S : class, new()
        {
            this.Content = (int) Contents.State;
            this.Bytes = serializationManager.SerializeToByteArray(state);
            this.Metadata = metadata;
        }

        public T Get<T>(SerializationManager serializationManager)
        {
            return serializationManager.DeserializeFromByteArray<T>(this.Bytes);
        }

        public byte[] Bytes { get; set; }
        public int Content { get; set; }
        public string Version { get; set; }
        public string Metadata { get; set; }
        public bool IsState => Content == (int) Contents.State;
    }

    public class AzureTableCustomTransactionalStorage<S, E> : ICustomTransactionalStorage<S, E>
        where S : class, new()
        where E : class
    {
        const string TableName = "TestCustomTransactionalStorageTable";
        private readonly Dictionary<string, CustomTransactionalStorageEntity> prepared;
        private readonly AzureTableDataManager<CustomTransactionalStorageEntity> storageManager;
        private readonly SerializationManager serializationManager;
        private CustomTransactionalStorageEntity stateEntity;
        private string partitionKey;
        private Logger logger;
        private Action<S, E> applicationFunction;

        public AzureTableCustomTransactionalStorage(GlobalConfiguration config, SerializationManager serializationManager)
        {
            this.storageManager = new AzureTableDataManager<CustomTransactionalStorageEntity>(TableName, config.DataConnectionString);
            this.serializationManager = serializationManager;
            this.prepared = new Dictionary<string, CustomTransactionalStorageEntity>();
        }

        public async Task Initialize(Grain grain, string stateName, Action<S, E> applicationFunction)
        {
            this.logger = grain.Runtime.GetLogger(GetType().Name);
            this.partitionKey = StoredName(grain, stateName);
            this.applicationFunction = applicationFunction;
            await this.storageManager.InitTableAsync();
        }

        public async Task<TransactionalStorageLoadResponse<S, E>> Load()
        {
            this.logger.Verbose("LoadInternal");
            IEnumerable<Tuple<CustomTransactionalStorageEntity, string>> entities = await storageManager.ReadAllTableEntriesForPartitionAsync(this.partitionKey);
            foreach (Tuple<CustomTransactionalStorageEntity, string> tuple in entities)
            {
                if (tuple.Item1.IsState)
                {
                    this.stateEntity = tuple.Item1;
                }
                else
                {
                    this.prepared[tuple.Item1.Version] = tuple.Item1;
                }
            }
            if (this.stateEntity == null)
            {
                this.stateEntity = CustomTransactionalStorageEntity.CreateFromState(this.serializationManager, this.partitionKey, new S());
            }
            return new TransactionalStorageLoadResponse<S, E>
            {
                ETag = this.stateEntity.ETag,
                StableState = this.stateEntity.Get<S>(this.serializationManager),
                JsonMetaData = this.stateEntity.Metadata,
                PreparedEvents = this.prepared.ToDictionary(kvp => kvp.Key, kvp => kvp.Value.Get<E>(serializationManager))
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
                prepared.Add(kvp.Key, entity);
                if (!prepareAndConfirm.Contains(kvp.Key))
                {
                    batchOperation.Insert(entity);
                }
                this.logger.Verbose($"Prepare {kvp.Key}");
            }

            foreach (var c in cancel)
            {
                CustomTransactionalStorageEntity entity = prepared[c];
                prepared.Remove(c);
                batchOperation.Delete(entity);
                this.logger.Verbose($"Cancel {c}");
            }

            S state = this.stateEntity.Get<S>(this.serializationManager);
            foreach (var c in confirm)
            {
                this.applicationFunction(state, prepared[c].Get<E>(this.serializationManager));
                CustomTransactionalStorageEntity entity = prepared[c];
                prepared.Remove(c);
                if (!prepareAndConfirm.Contains(c))
                {
                    batchOperation.Delete(entity);
                }
                this.logger.Verbose($"Confirm {c}");
            }
            this.stateEntity.SetState(this.serializationManager, state, jsonMetaData);
            if (string.IsNullOrEmpty(this.stateEntity.ETag))
            {
                batchOperation.Insert(this.stateEntity);
            }
            else
            {
                batchOperation.Replace(this.stateEntity);
            }
            try
            {
                await this.storageManager.PerformBatchOperation(batchOperation);
                this.logger.Verbose($"Updated {this.stateEntity.ETag}");
            }
            catch (Exception ex)
            {
                this.logger.Verbose($"Update failed {ex}");
                throw;
            }
            
            return this.stateEntity.ETag;
        }

        private string StoredName(Grain grain, string stateName)
        {
            return AzureStorageUtils.SanitizeTableProperty($"{grain.IdentityString}-{stateName}");
        }
    }
}
