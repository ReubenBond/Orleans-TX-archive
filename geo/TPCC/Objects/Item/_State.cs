using Operations;
using System;
using System.Collections.Generic;
using Orleans.Concurrency;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations.Item
{
    /// <summary>
    /// Information stored for each item.
    /// Shared globally by all warehouses and districts.
    /// </summary>
    [Serializable]
    public struct ItemState
    {
        public double ItemPrice { get; set; }
        public string ImageId { get; set; }
        public string ItemName { get; set; }
        public string ItemData { get; set; }
    }

}
