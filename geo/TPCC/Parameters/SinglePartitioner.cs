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
    public class SinglePartitioner : IPartitionOracle
    {
        public int Segments { get; set; }
 
        public string TargetPartition(IStorageOperation op)
        {
            return "one";
        }

        public string TargetPartition(IComposedOperation op)
        {
            return "one";
        }

        public string TargetPartition(Operations.Init op)
        {
            return "init";
        }
    }

}