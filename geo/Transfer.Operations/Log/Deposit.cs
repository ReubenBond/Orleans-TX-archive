using GeoBenchmarks.Operations;
using Orleans.Concurrency;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Transfer.Operations.Log
{
    public abstract class LogOperation
    {
        public string Key => "the-log-identifier";
    }

    [Serializable]
    public class LogState
    {
        public List<Object> OperationsLog { get; set; } = new List<Object>();
    }

    [Serializable, Immutable]
    public class Deposit : LogOperation, IUpdateOperation<LogState>
    {
        public Guid AccountNumber { get; set; }

        public int Amount { get; set; }

        public void Execute(LogState state)
        {
            state.OperationsLog.Add(this);
        }
    }
}