using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations.Item
{
    [Serializable]
    public class GetItemInfo : ItemOperation, IReadOperation<ItemState, Tuple<int, float, string, string>>
    {
        public Tuple<int, float, string, string> Execute(ItemState state)
        {
            return new Tuple<int, float, string, string>(state.ItemId, state.ItemPrice, state.ItemName, state.ItemData);
        }
    }
}