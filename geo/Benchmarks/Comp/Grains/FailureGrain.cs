using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Comp.Interfaces;
using Orleans;

namespace Comp.Grains
{
    class FailureGrain : Grain, IFailureGrain
    {
        public Task KillSilo()
        {
            System.Environment.Exit(0);

            return Task.CompletedTask;
        }
    }
}
