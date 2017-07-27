using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations.Warehouse
{
    [Serializable]
    public class GetItemsGuid: WarehouseOperation, IReadOperation<WarehouseState, List<Guid>>
    {
        /// <summary>
        /// The list of Item numeric Ids for which we want the Guids
        /// </summary>
        public List<int> NumericItemIds;

        public List<Guid> Execute(WarehouseState state)
        {
            List<Guid> ItemGuidList = new List<Guid>();
            foreach (int NumericItemId in this.NumericItemIds)
            {
                ItemGuidList.Add(state.ItemGuids[NumericItemId]);
            }
            return ItemGuidList;
        }
    }
}