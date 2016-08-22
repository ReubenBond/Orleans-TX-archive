using Size.Interfaces;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq;
using System.Diagnostics;
using System;
using Orleans;
using Orleans.MultiCluster;
using Orleans.Providers;
using Orleans.Runtime;
using GeoBenchmarks.Common;

#pragma warning disable 1998

namespace Size.Grains
{
    // super class for persistent size grains
    // subclasses do specify specific storage provider
    public abstract class PersistentSizeGrainBase : Orleans.Grain<SizeGrainState>, ISizeGrain
    {
        private int hits;
        //Logger logger;

        public virtual bool CacheReads { get { return true; } }

        //public override async Task OnActivateAsync()
        //{
        //logger = GetLogger();

        //logger.Info("OnActivateAsync Called");
        //   await base.OnActivateAsync();
        //logger.Info("OnActivateAsync Completed");
        //}

        public Task<StatResult> Collect()
        {
            Util.Fail("n/a on this grain");
            return null;
        }

        #region Queries

        public async Task<ReadResponse> Read(int length, int deactivate_threshold = int.MaxValue)
        {
                if (hits > 0 && !CacheReads)
                    await ReadStateAsync();

                var resp = new ReadResponse();
                resp.CacheHit = hits > 0;
                if (hits >= deactivate_threshold)
                    this.DeactivateOnIdle();
                hits++;
                if (length >= State.Buffer.Length)
                    // return random bytes
                    resp.Content = RandomBytes.GetRandomByteArray(length);
                else
                {
                    resp.Content = new Byte[length];
                    System.Buffer.BlockCopy(State.Buffer, 0, resp.Content, 0, length);
                }
                return resp;
        }

        #endregion

        #region Updates

        public async Task<bool> Write(Byte[] pPayload, int deactivate_threshold = int.MaxValue, bool startcollecting=false)
        {
                Debug.Assert(pPayload != null);
                var curhits = hits;
                if (hits >= deactivate_threshold)
                    this.DeactivateOnIdle();
                hits++;
                State.Buffer = pPayload;
                await WriteStateAsync();


                return hits > 1;
        }

        public async Task<bool> Edit(Byte[] pPayload, int size, int offset, int deactivate_threshold = int.MaxValue)
        {
                Debug.Assert(pPayload != null);
                var curhits = hits;
                if (hits >= deactivate_threshold)
                    this.DeactivateOnIdle();
                hits++;

                if (State.Buffer.Length != size)
                    State.Buffer = RandomBytes.GetRandomByteArray(size);

                var length = Math.Min(State.Buffer.Length - offset, pPayload.Length);
                if (length > 0)
                    System.Buffer.BlockCopy(pPayload, 0, State.Buffer, offset, length);

                await WriteStateAsync();

                return hits > 1;
        }

        #endregion
    }

    
   


}
