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
    public class CreateHistoryLine : HistoryOperation, IUpdateOperation<HistoryState>
    {
        public bool isInit;
        public string HistoryData { get; set; }
        public double HistoryAmount { get; set; }

        public void Execute(HistoryState state)
        {
            if (isInit)
                state.HistoryDataAmountList = new List<Tuple<string, double>>();
            state.HistoryDataAmountList.Add(new Tuple<string, double>(HistoryData, HistoryAmount));
            return;
        }

        public async Task Invoke(IContext context)
        {
            await context.Perform(this);
        }
    }
}