using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Operations.Implementation
{
    internal interface ITracerImpl
    {
        void Trace(Context context, string info);
    }
}
