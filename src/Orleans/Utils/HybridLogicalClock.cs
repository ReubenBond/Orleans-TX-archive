using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Orleans.Runtime
{
    public class HybridLogicalClock  
    {
        private DateTime value;

        public DateTime Read()
        {
            lock (this)
               return (value = new DateTime(Math.Max(value.Ticks + 1, DateTime.UtcNow.Ticks)));
        }

        public DateTime MergeAndRead(DateTime dt)
        {
            lock (this)
                return (value = new DateTime(Math.Max(Math.Max(value.Ticks + 1, dt.Ticks + 1), DateTime.UtcNow.Ticks)));
        }

    }
}
