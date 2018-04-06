using GeoBenchmarks.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TPCC.Operations;
using TPCC.Operations.Order;

namespace TPCC.Operations.Order
{
    public static class OrderUtils
    {
        public static Tuple<List<OrderLine>, bool> CreateOrderLines(int OrderLineNumber, Random localrandom, bool IsDebugTest, int NumberOfItems, bool isInit, string WarehouseId, string DistrictId, string CustomerId, DateTime NewOrderDateTime, int NumberOfWarehouses, bool AvoidDeadlocks, int RandomSeed)
        {
            List<int> ItemNumberList = new List<int>();
            bool isLocal = true;
            int OrderLineCount = localrandom.Next(5, 15);
            List<OrderLine> OrderLines = new List<OrderLine>();
            for (int i = 0; i < OrderLineCount; i++)
            {
                OrderLine OrderLine = new OrderLine();
                int ItemNumber;
                do
                {
                    if (IsDebugTest)
                    {
                        ItemNumber = localrandom.Next(0, NumberOfItems - 1);
                    }
                    else
                    {
                        ItemNumber = Support.NURand(localrandom, Math.Abs(RandomSeed % 8190), 8190, 0, NumberOfItems - 1);
                    }
                }
                while (ItemNumberList.Contains(ItemNumber)); // this loop check there are no duplicates.
                ItemNumberList.Add(ItemNumber);
                OrderLine.ItemId = Support.createItemIdFromNumber(ItemNumber);
                OrderLine.Quantity = localrandom.Next(1, 10);
                OrderLine.EntryDate = NewOrderDateTime;

                if (isInit) //Called on Init
                {
                    OrderLine.SupplyingWarehouseId = WarehouseId;
                    if (!IsDebugTest)
                    {
                        if (OrderLineNumber < 2100)
                        {
                            OrderLine.Amount = (double)localrandom.Next(1, 10000);
                            OrderLine.DeliveryDate = OrderLine.EntryDate;
                        }
                        else
                            OrderLine.Amount = 0;
                        OrderLine.DistrictInfo = CustomerId.PadLeft(24, 'L');
                        OrderLine.Quantity = 5;
                    }
                    else
                        OrderLine.Quantity = localrandom.Next(1, 10);
                }
                else
                {
                    // 1% of the times, the orderline has to be supplied by a remote warehouse.
                    OrderLine.SupplyingWarehouseId = Support.getRandomWarehouseId(WarehouseId, NumberOfWarehouses, 1);
                    if (OrderLine.SupplyingWarehouseId != WarehouseId)
                    {
                        isLocal = false;
                    }
                }


                OrderLines.Add(OrderLine);
            }
            if (AvoidDeadlocks)
            {
                OrderLines.Sort((a, b) => {
                    int x = a.SupplyingWarehouseId.CompareTo(b.SupplyingWarehouseId);
                    if (x != 0) return x;
                    return a.ItemId.CompareTo(b.ItemId);
                });
            }
            return new Tuple<List<OrderLine>, bool>(OrderLines, isLocal);
        }
    }
}
