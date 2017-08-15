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
    public class CreateHistoryLine : HistoryOperation, IMixedOperation<HistoryState, Tuple<bool, string>>
    {
        public bool isInit;
        public string HistoryData { get; set; }
        public double HistoryAmount { get; set; }

        public Tuple<bool, string> Execute(HistoryState state)
        {
            try
            {
                if (isInit)
                    state.HistoryDataAmountList = new List<Tuple<string, double>>();

                state.HistoryDataAmountList.Add(new Tuple<string, double>(HistoryData, HistoryAmount));
                return new Tuple<bool, string>(true, "ok.");
            }
            catch (Exception e)
            {
                return new Tuple<bool, string>(false, e.ToString());
            }
        }
    }
}