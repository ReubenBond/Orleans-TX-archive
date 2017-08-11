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
        public static List<OrderLine> CreateOrderLines(IRobotContext context, int OrderLineNumber, Random localrandom, bool IsDebugTest, int NumberOfItems, int Constant, string WarehouseId, string DistrictId, string CustomerId, DateTime NewOrderDateTime)
        {
            int OrderLineCount = localrandom.Next(5, 15);
            List<OrderLine> OrderLines = new List<OrderLine>();
            // ToDo: simulate the case of entrying wrong Item Ids (spec 2.4.1.5)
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
                    context.Trace($"Item Number: {ItemNumber}");
                }
                OrderLine.ItemId = WarehouseId + "-I" + ItemNumber.ToString().PadLeft(Support.itemIdStringSize, '0');
                OrderLine.SupplyingWarehouseId = WarehouseId;
                OrderLine.Quantity = localrandom.Next(1, 10);
                OrderLine.EntryDate = NewOrderDateTime;

                if (Constant == 1) //Called on Init
                {
                    if (!IsDebugTest)
                    {
                        if (OrderLineNumber < 2100)
                        {
                            OrderLine.Amount = (double)localrandom.Next(1, 9999);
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

                OrderLines.Add(OrderLine);
            }
            return OrderLines;
        }
    }
}
