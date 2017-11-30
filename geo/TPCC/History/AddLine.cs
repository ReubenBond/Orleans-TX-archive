using GeoBenchmarks.Operations;
using Orleans.Concurrency;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations.History
{
    [Serializable, Immutable]
    public class AddLine : HistoryOperation, IUpdateOperation<HistoryState>
    {
        public string HistoryData { get; set; }
        public double HistoryAmount { get; set; }

        public void Execute(HistoryState state)
        {
            state.Add(new Tuple<string, double>(HistoryData, HistoryAmount));
        }
    }
}