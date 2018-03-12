using Operations;
using Orleans.Concurrency;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Transfer.Operations
{
    [Serializable, Immutable]
    public class Partitioner : IPartitionOracle
    {

        public int NumPartitions { get; set; }


        private string BucketForAccount(Guid guid)
        {
            return BucketForKey(guid.ToString());
        }
        private string BucketForKey(string key)
        {
            return $"B{((uint)key.GetHashCode()) % NumPartitions}";
        }

      
        public string TargetPartition(IStorageOperation op)
        {
            return BucketForKey(op.Key);
        }

        public string TargetPartition(IComposedOperation op)
        {
            return null;
        }

        // for transfer operations, start the transaction on the same partition as the first account

        public string TargetPartition(Transfer.Operations.Bank.ParallelTransfer op)
        {
            return BucketForAccount(op.From);
        }

        public string TargetPartition(Transfer.Operations.Bank.Transfer op)
        {
            return BucketForAccount(op.From);
        }
    }

}