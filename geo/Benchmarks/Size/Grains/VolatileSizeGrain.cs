using Size.Interfaces;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq;
using System.Diagnostics;
using System;
using Orleans;
using Orleans.MultiCluster;
using GeoBenchmarks.Common;

#pragma warning disable 1998

namespace Size.Grains
{
    /// <summary>
    /// An implementation of a non-persistent, non-sequenced leaderboard grain
    /// To be used for reference performance
    /// </summary>
    public abstract class VolatileSizeGrain : Orleans.Grain, ISizeGrain
    {

        private Byte[] state = new Byte[0];
        private int hits;

        public Task<StatResult> Collect()
        {
            Util.Fail("n/a on this grain");
            return null;

        }
        #region Queries

        public Task<ReadResponse> Read(int length, int deactivate_threshold = int.MaxValue)
        {
                var resp = new ReadResponse();
                resp.CacheHit = hits > 0;
                //     if (hits >= deactivate_threshold)
                //        this.DeactivateOnIdle();
                hits++;
                if (length > state.Length)
                    // return random bytes
                    resp.Content = RandomBytes.GetRandomByteArray(length);
                else
                {
                    resp.Content = new Byte[length];
                    System.Buffer.BlockCopy(state, 0, resp.Content, 0, length);
                }
                return Task.FromResult(resp);
        }

        #endregion

        #region Updates

        public Task<bool> Write(Byte[] pPayload, int deactivate_threshold = int.MaxValue, bool startcollecting = false)
        {
                Debug.Assert(pPayload != null);
                if (hits >= deactivate_threshold)
                    this.DeactivateOnIdle();
                hits++;
                this.state = pPayload;
                return Task.FromResult(hits > 1);
        }

        public Task<bool> Edit(Byte[] pPayload, int size, int offset, int deactivate_threshold = int.MaxValue)
        {
                Debug.Assert(pPayload != null);
                if (hits >= deactivate_threshold)
                    this.DeactivateOnIdle();
                hits++;

                if (state.Length != size)
                    state = RandomBytes.GetRandomByteArray(size);

                var length = Math.Min(state.Length - offset, pPayload.Length);
                if (length > 0)
                {
                    System.Buffer.BlockCopy(pPayload, 0, state, offset, length);
                }
                return Task.FromResult(hits > 1);
        }

        #endregion
    }

   

}
