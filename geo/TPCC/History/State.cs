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
    /// The history state is a sequence of lines, each with a history data and amount.
    /// There is one history per customer
    /// </summary>
    [Serializable]
    public class HistoryState : List<Tuple<string, double>>
    {
    }


    /// <summary>
    /// Base class for all operations targeting Historys.
    /// </summary>
    [Serializable, Immutable]
    public abstract class HistoryOperation : IStorageOperation<HistoryState>
    {
        /// <summary>
        /// History state is keyed by the history id
        /// </summary>
        public string Key => HistoryId;

        /// <summary>
        /// format WNN-DN-HNNNN (max of 3k Historys per district), 
        /// example: W00-D0-H2500 is History 2501 from district 1 and warehouse1
        /// </summary>
        public string HistoryId { get; set; }
    }

}
