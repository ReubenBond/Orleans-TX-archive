using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Orleans.Concurrency;

// TODO: implement the following operations.
//  get_order_info
//  get_by_lastname
//  update_data(amount)

namespace TPCC.Operations.History
{
    /// <summary>
    /// Base class for all operations targeting Historys.
    /// </summary>
    [Serializable, Immutable]
    public abstract class HistoryOperation : IStorageOperation<HistoryState>
    {
        /// <summary>
        /// GrainId and Tpc-c addressable ID
        /// Should be of the form: WNN-DN-HNNNN (max of 3k Historys per district), 
        /// example: W00-D0-H2500 is History 2501 from district 1 and warehouse1
        /// </summary>
        public string HistoryId { get; set; }

        public string Key => HistoryId;
    }

    [Serializable]
    public class HistoryState
    {
        public List<Tuple<string, double>> HistoryDataAmountList;
    }
}
