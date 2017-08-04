using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations.Item
{
    [Serializable]
    public class CreateItem : ItemOperation, IMixedOperation<ItemState, bool>
    {
        public string Name { get; set; }
        public string Data { get; set; }
        public string ImageId { get; set; }
        public double Price { get; set; }

        public bool Execute(ItemState state)
        {
            state.ImageId = ImageId;
            state.ItemName = Name;
            state.ItemData = Data;
            state.ItemPrice = Price;

            return true;
        }
    }
}