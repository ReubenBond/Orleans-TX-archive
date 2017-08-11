using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations.Order
{
    [Serializable]
    public class GetItemIds : OrderOperation, IReadOperation<OrderState, List<string>>
    {
        public List<string> Execute(OrderState state)
        {
            List<string> ItemIds = new List<string>();
            foreach( OrderLine orderLine in state.OrderLines) 
                ItemIds.Add(orderLine.ItemId);
            return ItemIds;
        }
    }
}