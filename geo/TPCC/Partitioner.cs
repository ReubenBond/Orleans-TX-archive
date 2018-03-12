using Operations;
using Orleans.Concurrency;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations
{
    [Serializable, Immutable]
    public class Partitioner : IPartitionOracle
    {

        public int ItemGrainBuckets { get; set; }

 
        public string TargetPartition(IStorageOperation op)
        {
            return "one";
        }

        public string TargetPartition(IComposedOperation op)
        {
            return "one";
        }
 
    }

}