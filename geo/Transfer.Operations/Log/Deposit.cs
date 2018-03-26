using Operations;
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
    public class DepositRecord : StorageOperation<LogState>, IUpdateOperation<LogState>
    {
        public override String Key => AccountNumber.ToString();

        public Guid AccountNumber { get; set; }

        public int Amount { get; set; }

        public void Execute(LogState state)
        {
            state.Log.Add($"Deposited {Amount} into {AccountNumber}.");
        }
    }
}