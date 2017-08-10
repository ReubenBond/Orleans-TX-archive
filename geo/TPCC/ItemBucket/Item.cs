using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations.ItemBucket
{
    [Serializable]
    public class Item
    {
        public Guid ItemId { get; set; }

        public double Price { get; set; }

        public String Name { get; set; }

        public String Data { get; set; }
    }

}
