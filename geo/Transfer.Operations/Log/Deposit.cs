using GeoBenchmarks.Operations;
using Orleans.Concurrency;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Transfer.Operations.Log
{
    [Serializable]
    public class LogState
    {
        public List<String> Log { get; set; } = new List<String>();
    }

    [Serializable, Immutable]
    public class Deposit : IMixedOperation<LogState, bool>
    {
        public String Key => AccountNumber.ToString();

        public Guid AccountNumber { get; set; }

        public int Amount { get; set; }

        public bool Execute(LogState state)
        {
            state.Log.Add($"Deposited {Amount} into {AccountNumber}.");

            return true;
        }

        public async Task Invoke(IContext context)
        {
            await context.Perform(this);
        }
    }
}