using Operations;
using System;
using System.Collections.Generic;
using Orleans.Concurrency;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations.DistrictOrderList
{
    /// <summary>
    /// The order list keeps the latest 20 orders of a district, used by the stock level transaction.
    /// </summary>
    [Serializable]
    public class OrderListState : Queue<string>
    {
    }
   
}
