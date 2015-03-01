using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Orleans.Transactions
{
    internal class GrainVersion
    {
        public GrainVersion()
        {
            Read = 0;
            Writes = new LinkedList<WriteVersion>();
        }

        public LinkedList<WriteVersion> Writes { get; set; }
        public long Read { get; set; }
    }
}
