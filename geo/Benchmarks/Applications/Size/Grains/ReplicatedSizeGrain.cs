#if OnGeoBranch

using Orleans;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Diagnostics;
using Size.Interfaces;
using Orleans.Providers;
using Orleans.QueuedGrains;
using Orleans.LogViews;
using GeoBenchmarks.Common;

#pragma warning disable 1998

namespace Size.Grains
{
    public abstract class ReplicatedSizeGrain : QueuedGrainWithApplicableDeltas<SizeGrainState>
    {
        private int hits;

        #region Queries

        public async Task<ReadResponse> ReadAsync(int length, int deactivate_threshold, bool strongsync)
        {
            var resp = new ReadResponse();
            resp.CacheHit = hits > 0;
            if (hits >= deactivate_threshold)
                this.DeactivateOnIdle();
            hits++;
            if (strongsync)
                await SynchronizeNowAsync();
            var state = TentativeState;
            if (length >= state.Buffer.Length)
                // return random bytes
                resp.Content = RandomBytes.GetRandomByteArray(length);
            else
            {
                resp.Content = new Byte[length];
                System.Buffer.BlockCopy(state.Buffer, 0, resp.Content, 0, length);
            }
            return resp;
        }

        #endregion

        #region Updates
   
        

        public virtual async Task<bool> WriteAsync(Byte[] pPayload, int deactivate_threshold, bool strongsync)
        {
            Debug.Assert(pPayload != null);
            var curhits = hits;
            if (hits >= deactivate_threshold)
                this.DeactivateOnIdle();
            hits++;
            EnqueueUpdate(new Write() { What = pPayload });
            if (strongsync)
                await ConfirmUpdates();
            return hits > 1;
        }

        public virtual async Task<bool> EditAsync(Byte[] pPayload, int size, int offset, int deactivate_threshold, bool strongsync)
        {
            Debug.Assert(pPayload != null);
            if (hits >= deactivate_threshold)
                this.DeactivateOnIdle();
            hits++;
            EnqueueUpdate(new Edit() { Size = size, What = pPayload });
            if (strongsync)
                await ConfirmUpdates();
            return hits > 1;
        }

        #endregion
    }

    [Serializable]
    public class Write : IUpdateOperation<SizeGrainState>
    {

        public Byte[] What { get; set; }

        public void ApplyToState(SizeGrainState s)
        {
            s.Buffer = What;
        }
    }

    [Serializable]
    public class Edit : IUpdateOperation<SizeGrainState>
    {
        public int Size { get; set; }
        public Byte[] What { get; set; }
        public int Offset { get; set; }

        public void ApplyToState(SizeGrainState s)
        {
            if (s.Buffer.Length != Size)
                s.Buffer = RandomBytes.GetRandomByteArray(Size);
            var length = Math.Min(s.Buffer.Length - Offset, What.Length);
            if (length > 0)
            {
                System.Buffer.BlockCopy(What, 0, s.Buffer, Offset, length);
            }
        }
    }
}

#endif