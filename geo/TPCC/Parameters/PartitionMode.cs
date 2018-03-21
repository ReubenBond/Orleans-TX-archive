using Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations
{
    public enum PartitionMode
    {
        None,
        Object,
        Single,
        District,
        Warehouse
    }

    public static class PartitionModeSelector
    {
        public static IPartitionOracle GetPartitionOracle(Parameters parameters)
        {
            switch(parameters.Partitioning)
            {
                case PartitionMode.None:
                default:
                    throw new Exception("invalid parameter: Partition");

                case PartitionMode.Object:
                    return null;

                case PartitionMode.Single:
                    return new SinglePartitioner()
                    {
                        Segments = parameters.Segments
                    };

                case PartitionMode.Warehouse:
                    return new Partitioner()
                    {
                        SegmentSize = parameters.NumberOfItems / parameters.Segments,
                        PartitionByDistrict = false
                    };

                case PartitionMode.District:
                    return new Partitioner()
                    {
                        SegmentSize = parameters.NumberOfItems / parameters.Segments,
                        PartitionByDistrict = true
                    };

            }
        }
    }
}
