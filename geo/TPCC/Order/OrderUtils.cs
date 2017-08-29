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
        public static Tuple<List<OrderLine>, bool> CreateOrderLines(ITracingRobotContext context, int OrderLineNumber, Random localrandom, bool IsDebugTest, int NumberOfItems, int Constant, string WarehouseId, string DistrictId, string CustomerId, DateTime NewOrderDateTime, int NumberOfWarehouses)
        {
            bool isLocal = true;
            int OrderLineCount = localrandom.Next(5, 15);
            List<OrderLine> OrderLines = new List<OrderLine>();
            for (int i = 0; i < OrderLineCount; i++)
            {
                OrderLine OrderLine = new OrderLine();
                // ToDo: simulate the case where a remote warehouse ID is selected (spec 2.4.1.5)
                int ItemNumber;
                if (IsDebugTest)
                {
                    ItemNumber = localrandom.Next(0, NumberOfItems - 1);
                }
                else
                {
                    ItemNumber = Support.NURand(localrandom, Constant, 8190, 0, NumberOfItems - 1);
                }
                OrderLine.ItemId = WarehouseId + "-I" + ItemNumber.ToString().PadLeft(Support.itemIdStringSize, '0');
                OrderLine.Quantity = localrandom.Next(1, 10);
                OrderLine.EntryDate = NewOrderDateTime;

                if (Constant == 1) //Called on Init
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
                    if (localrandom.Next(1, 101) == 1)
                    {
                        int servingWarehouseNumber;
                        var warehouseNumber = Support.getWarehouseNumberFromId(WarehouseId);
                        do
                            servingWarehouseNumber = localrandom.Next(0, NumberOfWarehouses);
                        while (servingWarehouseNumber == warehouseNumber);
                        OrderLine.SupplyingWarehouseId = Support.createWarehouseId(servingWarehouseNumber);

                    }
                    else
                        OrderLine.SupplyingWarehouseId = WarehouseId;
                }

                OrderLines.Add(OrderLine);
            }
            return new Tuple<List<OrderLine>, bool>(OrderLines, isLocal);
        }
    }
}
