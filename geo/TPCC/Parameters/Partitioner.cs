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
        public int SegmentSize { get; set; }

        public bool PartitionByDistrict { get; set; }

        public bool PartitionStock { get; set; }


        #region Initialization

        public string TargetPartition(Init op)
        {
            return InitPartition(op.Offset);
        }
        public string TargetPartition(InitCustomers op)
        {
            return DistrictPartition(op.WarehouseId + "-D" + op.DistrictNumber.ToString());
        }
        public string TargetPartition(InitOrders op)
        {
            return DistrictPartition(op.WarehouseId + "-D" + op.DistrictNumber.ToString());
        }
        public string TargetPartition(InitItems op)
        {
            return SegmentPartition(op.SegmentNumber);
        }
        public string TargetPartition(InitStock op)
        {
            return WarehousePartition(op.WarehouseId);
        }

        #endregion

        #region Transactions

        public string TargetPartition(Delivery op)
        {
            return WarehousePartition(op.WarehouseId);
        }
        public string TargetPartition(NewOrder op)
        {
            return DistrictPartition(op.DistrictId);
        }
        public string TargetPartition(OrderStatus op)
        {
            return DistrictPartition(op.DistrictId);
        }
        public string TargetPartition(Payment op)
        {
            return DistrictPartition(op.DistrictId);
        }
        public string TargetPartition(StockLevel op)
        {
            return DistrictPartition(op.DistrictId);
        }
        public string TargetPartition(StockLevelPart1 op)
        {
            return DistrictPartition(op.DistrictId);
        }
        public string TargetPartition(StockLevelPart2 op)
        {
            return StockPartition(op.WarehouseId, op.Segment * SegmentSize);
        }

        #endregion

        #region Objects

        public string TargetPartition(Customer.CustomerOperation op)
        {
            return DistrictPartition(Support.getDistrictPrefix(op.CustomerId));
        }
        public string TargetPartition(CustomerList.CustomerListOperation op)
        {
            return DistrictPartition(Support.getDistrictPrefix(op.CustomerListId));
        }
        public string TargetPartition(District.DistrictOperation op)
        {
            return DistrictPartition(op.DistrictId);
        }
        public string TargetPartition(DistrictNewOrderQueue.DistrictNewOrderQueueOperation op)
        {
            return DistrictPartition(Support.getDistrictPrefix(op.NewDistrictOrderQueueId));
        }
        public string TargetPartition(DistrictOrderList.DistrictOrderListOperation op)
        {
            return DistrictPartition(Support.getDistrictPrefix(op.DistrictOrderListId));
        }
        public string TargetPartition(History.HistoryOperation op)
        {
            return DistrictPartition(Support.getDistrictPrefix(op.HistoryId));
        }
        public string TargetPartition(Item.ItemOperation op)
        {
            return SegmentPartition(Support.getItemNumber(op.ItemId));
        }
        public string TargetPartition(Order.OrderOperation op)
        {
            return DistrictPartition(Support.getDistrictPrefix(op.OrderId));
        }
        public string TargetPartition(Stock.StockOperation op)
        {
            return StockPartition(Support.getWarehousePrefix(op.StockId), Support.getItemNumberFromStockId(op.StockId));
        }
        public string TargetPartition(Warehouse.WarehouseOperation op)
        {
            return WarehousePartition(op.WarehouseId);
        }

        #endregion

        private string InitPartition(int offset)
        {
            return $"pI{offset}";
        }
        private string WarehousePartition(string warehouse)
        {
            return $"p{warehouse}";
        }
        private string StockPartition(string warehouse, int item)
        {
            return PartitionStock ? $"p{warehouse}-S{item / SegmentSize}" : WarehousePartition(warehouse);
        }
        private string DistrictPartition(string district)
        {
            return PartitionByDistrict ? $"p{district}" : WarehousePartition(Support.getWarehousePrefix(district));
        }
        private string SegmentPartition(int item)
        {
            return $"p{item / SegmentSize}";
        }

       
    }

}