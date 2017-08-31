using GeoBenchmarks.Operations;
using Orleans.Concurrency;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Transfer.Operations
{
    [Serializable, Immutable]
    public class Bucketer : IBucketer
    {

        public int NumBuckets { get; set; }

        public bool UseBucketFor<Type>(string Key, out string Bucket)
        {
            // no need to distinguish types... there is only one type here (Account)
           Bucket = $"B{((uint) Key.GetHashCode()) % NumBuckets}";
           return true;
        }
    }

}