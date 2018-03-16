using Operations;
using Orleans.Concurrency;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Benchmarks
{
    [Serializable, Immutable]
    public class Partitioner : IPartitionOracle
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