using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Operations
{
    public interface IPartitionOracle
    {
        // overload and dispatch dynamically: 
        // string TargetPartition(Operation op)
    }

    [Serializable]
    internal class DefaultPartitionOracle : IPartitionOracle
    {
        internal static DefaultPartitionOracle Instance = new DefaultPartitionOracle();

        public string TargetPartition(IStorageOperation op)
        {
            return op.Key;
        }
        public string TargetPartition(IComposedOperation op)
        {
            return null; // execute wherever convenient
        }
    }
}
