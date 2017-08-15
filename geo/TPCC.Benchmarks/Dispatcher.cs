using GeoBenchmarks.Common;
using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TPCC.Operations;
using TPCC.Operations.Order;

namespace TPCC.Benchmarks
{
    public class Dispatcher
    {
        public static BenchmarkOperation getTPCCTransaction(BaseParameters parameters, Random random)
        {
            if (!parameters.IsTpccWorkload)
                return parameters.BenchmarkOperation;

            // use the mix defined in the TPCC spec, section 5.2.5.7
            int randomNumber = random.Next(0, 100);
            if (randomNumber <= 42) // 42% of payment transactions
                return BenchmarkOperation.Payment;
            if (randomNumber <= 88) // 46% of new order transactions
                return BenchmarkOperation.NewOrder;
            if (randomNumber <= 92) // 4% of orderstatus
                return BenchmarkOperation.OrderStatus;
            if (randomNumber <= 96) // 4 % of delivery transactions
                return BenchmarkOperation.Delivery;
            // 4% of stock level transactions.
            return BenchmarkOperation.StockLevel;
        }

        public static async Task<Tuple<bool, string>> Execute(ITracingRobotContext context, BaseParameters parameters, Random random)
        {
            var operationsClientContext = OperationsClient.GetContext(parameters.Implementation);
            IComposedOperation<Tuple<bool, string>> op;
            //ToDo: now all transactions are local and served by one warehouse.
            string WarehouseId = "W00";

            BenchmarkOperation TransactionType = getTPCCTransaction(parameters, random);

            switch (TransactionType)
            {
                // RUNNING NEW ORDER TRANSACTION
                case BenchmarkOperation.NewOrder:
                    // Define the parameters of this new order transaction.
                    bool IsLocal = true; // as there is a single warehouse.
                                         // District ID.
                    string DistrictId = WarehouseId + "-D" + random.Next(0, parameters.NumberOfDistricts).ToString();
                    // Customer ID (concatenate the district Id to a number between 1 and 3000,
                    // and add zero padding to make it four digit.
                    string CustomerId = Support.generateRandomCustomerId(parameters.IsDebugTest, parameters.CustomersPerDistrict, random, parameters.Constant, DistrictId);
                    // Order Lines
                    DateTime NewOrderDateTime = DateTime.Now;
                    List<OrderLine> OrderLines = OrderUtils.CreateOrderLines(context, 0, random, parameters.IsDebugTest, parameters.NumberOfItems, 1, WarehouseId, DistrictId, CustomerId, NewOrderDateTime);

                    if (parameters.commentsOn)
                    {
                        context.Trace($"Issuing NewOrderTransaction " +
                            $"with WarehouseId {WarehouseId}," +
                            $"DistrictId {DistrictId}," +
                            $"CustomerId {CustomerId}," +
                            $"OrderLineCount {OrderLines.Count}," +
                            $"NewOrderDateTime {NewOrderDateTime}," +
                            $".");
                        foreach (OrderLine o in OrderLines)
                        {
                            context.Trace($"OrderLine: {o.ItemId}, OrderLineId {o.OrderLineId}, Quantity {o.Quantity}, SupplyingWarehouseId {o.SupplyingWarehouseId}, EntryDate {o.EntryDate}");
                        }
                    }
                    // create a new order transaction with the parameters just created
                    op = new NewOrder(WarehouseId, DistrictId, CustomerId, OrderLines, IsLocal, parameters.NumberOfItems / parameters.ItemGrainBuckets, 0);
                    context.Trace("New Order: Created New order op to run...");
                    break;

                case BenchmarkOperation.Payment:
                    // RUNNING PAYMENT TRANSACTION
                    DistrictId = WarehouseId + "-D" + random.Next(0, parameters.NumberOfDistricts).ToString();

                    // ToDo: get the client ID by last name 60% of the times, and from a remote warehouse 15% of the time.

                    CustomerId = Support.generateRandomCustomerId(parameters.IsDebugTest, parameters.CustomersPerDistrict, random, parameters.Constant, DistrictId);
                    double AmountPayed = (double)random.Next(1, 5000);
                    DateTime PaymentDate = DateTime.Now;
                    IsLocal = true; // TODO: change this when we suppport multiple warehouses.
                    op = new Payment
                    {
                        WarehouseId = WarehouseId,
                        DistrictId = DistrictId,
                        CustomerId = CustomerId,
                        Amount = AmountPayed,
                        PaymentDate = PaymentDate,
                        IsLocal = IsLocal
                    };

                    if (parameters.commentsOn)
                    {
                        context.Trace($"Issuing PAYMENT transaction " +
                            $"with WarehouseId {WarehouseId}," +
                            $"DistrictId {DistrictId}," +
                            $"CustomerId {CustomerId}," +
                            $"AmountPayed {AmountPayed}," +
                            $"PaymentDate {PaymentDate}," +
                            $"{IsLocal} IsLocal," +
                            $".");

                        context.Trace("Created Payment transaction to run...");
                    }
                    break;
                case BenchmarkOperation.OrderStatus:
                    // RUNNING ORDER STATUS TRANSACTION
                    DistrictId = WarehouseId + "-D" + random.Next(0, parameters.NumberOfDistricts).ToString();
                    CustomerId = Support.generateRandomCustomerId(parameters.IsDebugTest, parameters.CustomersPerDistrict, random, parameters.Constant, DistrictId);
                    op = new OrderStatus
                    {
                        CustomerId = CustomerId
                    };
                    context.Trace($"Created Order Status transactopn op to run for client {CustomerId}...");
                    break;
                case BenchmarkOperation.Delivery:
                    // RUNNING DELIVERY TRANSACTION
                    op = new Delivery
                    {
                        WarehouseId = WarehouseId,
                        DeliveryDateTime = DateTime.Now,
                        CarrierId = random.Next(0, 9).ToString().PadLeft(Support.carrierStringSize, '0'),
                        NumberOfDistricts = parameters.NumberOfDistricts
                    };
                    context.Trace($"Created Delivery transaction op to run...");
                    break;
                case BenchmarkOperation.StockLevel:
                    // RUNNING STOCK LEVEL TRANSACTION
                    var districtId = Support.createDistrictId(context.RobotNumber % parameters.NumberOfDistricts, WarehouseId);
                    var threshold = random.Next(10, 20);
                    op = new StockLevel
                    {
                        WarehouseId = WarehouseId,
                        DistrictId = districtId,
                        Threshold = threshold
                    };
                    context.Trace($"Created Stock Level transaction op to run with WarehouseId = {WarehouseId}, DistrictId = {districtId}, Threshold = {threshold} ...");
                    break;
                default:
                    throw new System.ArgumentException($"Invalid benchmark operation.", $"parameters.BenchmarkOperation: {parameters.BenchmarkOperation}");
            }

            context.Trace($"ThroughputScenario: wait for operation {parameters.BenchmarkOperation} to succeed");
            return await operationsClientContext.Perform(op);
        }
    }
}
