using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GeoBenchmarks.Operations
{
    public interface IBucketer
    {
        bool UseBucketFor<Type>(string Key, out string Bucket);
    }

   
}
