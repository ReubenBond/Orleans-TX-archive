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
        /// <summary>
        /// GrainId and Tpc-c addressable ID
        /// Should be of the form: WNN-INNNNN, 
        /// example: W00-I55000 is item 55001 from at warehouse1
        /// </summary>
        public string ItemId;

        public string Key => ItemId;
    }

    [Serializable]
    public class ItemState
    {
        public double ItemPrice;
        public string ImageId;
        public string ItemName;
        public string ItemData;

    }
}
