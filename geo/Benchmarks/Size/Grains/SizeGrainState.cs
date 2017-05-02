using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Orleans;

namespace Size.Grains
{
    [Serializable]
    public class SizeGrainState  
    {
        public Byte[] Buffer { get; set; }

        public SizeGrainState()
        {
            Buffer = new Byte[0];
        }
    }

}
