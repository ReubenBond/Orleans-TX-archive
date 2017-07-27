using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations.Item
{
    [Serializable]
    public abstract class ItemOperation : IStorageOperation<ItemState>
    {
        public Guid ItemGuid;

        public string Key => ItemGuid.ToString();
    }

    [Serializable]
    public class ItemState
    {
        // the ItemId is a numeric value in 1...TotalNumberOfItems (NumberOfWharehouses x 10k)
        // it is different from the ItemGuid (grainID) in the sense that is used by Tpc-c for
        // determining if a client is trying to perform an operation on an existing Item or not.
        // The negative case is ilustrated by the TPC-C spec, section 
        public int ItemId;
        public float ItemPrice;
        public string ItemName;
        public string ItemData;

    }
}
