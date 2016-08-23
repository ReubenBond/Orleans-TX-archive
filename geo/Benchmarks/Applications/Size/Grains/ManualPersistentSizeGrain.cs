using Size.Interfaces;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq;
using System.Diagnostics;
using System;
using Orleans;
using Orleans.MultiCluster;
using GeoBenchmarks.Common;
using Microsoft.WindowsAzure.Storage.Table;

#pragma warning disable 1998

namespace Size.Grains
{
    /// <summary>
    /// An implementation of a non-persistent, non-sequenced leaderboard grain
    /// To be used for reference performance
    /// </summary>
    public class CustomPersistentBaseline : Orleans.Grain, ISizeGrain
    {

        SizeGrainEntity entity;
        private int hits;

        private const string SIZEGRAINTABLE = "sizegrainstate";
        private CloudTable tableref;

        public virtual bool CacheReads { get { return true; } }

        public class SizeGrainEntity : TableEntity
        {
            public Byte[] Content { get; set; }
        }

        protected async Task ReadFromStorageAsync()
        {
            var key = this.GetPrimaryKeyLong().ToString();
            TableOperation op = TableOperation.Retrieve<SizeGrainEntity>(key, key);
            entity = (SizeGrainEntity) (await tableref.ExecuteAsync(op)).Result;
            if (entity == null)
                entity = new SizeGrainEntity() { 
                    PartitionKey = key, 
                    RowKey = key,
                    Content = new byte[0]
                };
        }


        protected async Task WriteToStorageAsync()
        {
            var tries = 2;
            while (tries-- > 0)
            {
                bool createtable = false;

                TableOperation op = TableOperation.InsertOrReplace(entity);
                try
                {
                    await tableref.ExecuteAsync(op);
                    return;
                }
                catch (Microsoft.WindowsAzure.Storage.StorageException e)
                {
                    if (e.Message.Contains("Not Found"))
                        createtable = true;
                    else
                        throw e;
                }

                if (createtable)
                    await tableref.CreateIfNotExistsAsync();

            }
        }

        public override async Task OnActivateAsync()
        {
            var basetask = base.OnActivateAsync();
            var x = Config.GetConductorStorage();
            tableref = x.CreateCloudTableClient().GetTableReference(SIZEGRAINTABLE);
            await ReadFromStorageAsync();
            await basetask;
        }

        public Task<StatResult> Collect()
        {
            Util.Fail("n/a on this grain");
            return null;
        }

        #region Queries



        public async Task<ReadResponse> Read(int length, int deactivate_threshold = int.MaxValue)
        {
            if (hits > 0 && !CacheReads)
                await ReadFromStorageAsync();

            var resp = new ReadResponse();
            resp.CacheHit = hits > 0;
            if (hits >= deactivate_threshold)
                this.DeactivateOnIdle();
            hits++;
            if (length > this.entity.Content.Length)
                // return random bytes
                resp.Content = RandomBytes.GetRandomByteArray(length);
            else
            {
                resp.Content = new Byte[length];
                System.Buffer.BlockCopy(this.entity.Content, 0, resp.Content, 0, length);
            }
            return resp;
        }

        #endregion

        #region Updates

        public async Task<bool> Write(Byte[] pPayload, int deactivate_threshold = int.MaxValue, bool startcollecting = false)
        {
            Debug.Assert(pPayload != null);
            if (hits >= deactivate_threshold)
                this.DeactivateOnIdle();
            hits++;
            this.entity.Content = pPayload;

            await WriteToStorageAsync();

            return hits > 1;
        }

        public async Task<bool> Edit(Byte[] pPayload, int size, int offset, int deactivate_threshold = int.MaxValue)
        {
            Debug.Assert(pPayload != null);
            if (hits >= deactivate_threshold)
                this.DeactivateOnIdle();
            hits++;
            if (this.entity.Content.Length != size)
                this.entity.Content = RandomBytes.GetRandomByteArray(size);
            var length = Math.Min(this.entity.Content.Length - offset, pPayload.Length);
            if (length > 0)
            {
                System.Buffer.BlockCopy(pPayload, 0, this.entity.Content, offset, length);
            }
            await WriteToStorageAsync();
            return hits > 1;
        }

        #endregion
    }

   

}
