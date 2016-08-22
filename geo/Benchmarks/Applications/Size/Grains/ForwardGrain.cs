using Size.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Orleans;

namespace Size.Grains
{
    public abstract class ForwardGrain : Orleans.Grain, ISizeGrain
    { 
        protected abstract string ClassName { get; }

        protected ISizeGrain Target
        {
            get
            {
                return GrainFactory.GetGrain<ISizeGrain>(this.GetPrimaryKeyLong(), ClassName);
            }
        }

        public Task<StatResult> Collect()
        {
           return Target.Collect();
        }        

        public Task<ReadResponse> Read(int length, int deactivate_threshold = int.MaxValue)
        {
            return Target.Read(length, deactivate_threshold);
        }
       
        public Task<bool> Write(Byte[] pPayload, int deactivate_threshold = int.MaxValue, bool startcollecting = false)
        {
            return Target.Write(pPayload, deactivate_threshold, startcollecting);
        }

        public Task<bool> Edit(Byte[] pPayload, int size, int offset, int deactivate_threshold = int.MaxValue)
        {
            return Target.Edit(pPayload, size, offset, deactivate_threshold);
        }

    }
}

