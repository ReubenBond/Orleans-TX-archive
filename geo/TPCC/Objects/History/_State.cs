using Operations;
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

}
