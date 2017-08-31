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

        public static Task<Tuple<bool, string>> Execute(ITracingRobotContext context, BaseParameters parameters, Random random)
        {
            var RandomTxSelector = new Random(random.Next());
            var operationsClientContext = OperationsClient.GetContext(parameters.Implementation);
            IComposedOperation<Tuple<bool, string>> op;
            string RobotWarehouseId = Support.createWarehouseId(context.RobotNumber % parameters.NumberOfWarehouses);

            BenchmarkOperation TransactionType = getTPCCTransaction(parameters, RandomTxSelector);

            switch (TransactionType)
            {
                // RUNNING NEW ORDER TRANSACTION
                case BenchmarkOperation.NewOrder:
                    // Define the parameters of this new order transaction.

                    // define if the transaction will abort.
                    bool mustAbort = random.Next(1, 100) == 1;
                    
                    // districtId
                    string DistrictId = RobotWarehouseId + "-D" + random.Next(0, parameters.NumberOfDistricts).ToString();
                    
                    // Customer ID (concatenate the district Id to a number between 1 and 3000,
                    // and add zero padding to make it four digit.
                    string CustomerId = Support.generateRandomCustomerId(parameters.IsDebugTest, parameters.CustomersPerDistrict, random, parameters.Constant, DistrictId);
                    
                    // Order Lines and isLocal
                    DateTime NewOrderDateTime = DateTime.Now;
                    Tuple<List<OrderLine>, bool> Result = OrderUtils.CreateOrderLines(context, 0, random, parameters.IsDebugTest, parameters.NumberOfItems, parameters.Constant, RobotWarehouseId, DistrictId, CustomerId, NewOrderDateTime, parameters.NumberOfWarehouses);
                    List<OrderLine> OrderLines = Result.Item1;
                    bool IsLocal = Result.Item2;

                    if (parameters.commentsOn)
                    {
                        context.Trace($"Issuing NewOrderTransaction " +
                            $"with WarehouseId {RobotWarehouseId}," +
                            $"DistrictId {DistrictId}," +
                            $"CustomerId {CustomerId}," +
                            $"OrderLineCount {OrderLines.Count}," +
                            $"NewOrderDateTime {NewOrderDateTime}," +
                            $"MustAbort {mustAbort}," +
                            $".");
                        //foreach (OrderLine o in OrderLines)
                        //{
                        //    context.Trace($"OrderLine: {o.ItemId}, OrderLineId {o.OrderLineId}, Quantity {o.Quantity}, SupplyingWarehouseId {o.SupplyingWarehouseId}, EntryDate {o.EntryDate}");
                        //}
                    }
                    // create a new order transaction with the parameters just created
                    op = new NewOrder(RobotWarehouseId, DistrictId, CustomerId, OrderLines, IsLocal, parameters.NumberOfItems / parameters.ItemGrainBuckets, 0, mustAbort);
                    break;

                case BenchmarkOperation.Payment:
                    // RUNNING PAYMENT TRANSACTION
                    IsLocal = true;
                    bool ByLastName;
                   
                    DistrictId = RobotWarehouseId + "-D" + random.Next(0, parameters.NumberOfDistricts).ToString();

                    // get the client ID by last name 60% of the times, and from a remote warehouse 15% of the time.
                    var LastNameInfo = Support.CustomerByNameOrId(random, DistrictId, parameters.Constant, parameters.IsDebugTest, parameters.CustomersPerDistrict);
                    CustomerId = LastNameInfo.Item1;
                    ByLastName = LastNameInfo.Item2;
                    // the customer ID must be selected from the warehouse local to the Robot.
                    // Update the warehouse: use remote warehouse and district 15% of times.
                    string WarehouseId = Support.getRandomWarehouseId(RobotWarehouseId, parameters.NumberOfWarehouses, 15);
                    // update the district id to be related to the new selected warehouse.
                    if (RobotWarehouseId != WarehouseId)
                    { 
                        DistrictId = Support.createDistrictId(Support.getDistrictNumberFromId(DistrictId), RobotWarehouseId);
                        IsLocal = false;
                    }
                    
                    double AmountPayed = (double)random.Next(1, 5000);
                    DateTime PaymentDate = DateTime.Now;
                    op = new Payment
                    {
                        WarehouseId = WarehouseId,
                        DistrictId = DistrictId,
                        CustomerId = CustomerId,
                        Amount = AmountPayed,
                        PaymentDate = PaymentDate,
                        IsLocal = IsLocal,
                        ByLastName = ByLastName
                    };

                    if (parameters.commentsOn)
                    {
                        context.Trace($"Issuing PAYMENT transaction " +
                            $"with WarehouseId {WarehouseId}," +
                            $"DistrictId {DistrictId}," +
                            $"CustomerId {CustomerId}," +
                            $"AmountPayed {AmountPayed}," +
                            $"PaymentDate {PaymentDate}," +
                            $"ByLastName {ByLastName}," +
                            $"{IsLocal} IsLocal," +
                            $".");
                    }
                    break;
                case BenchmarkOperation.OrderStatus:
                    // RUNNING ORDER STATUS TRANSACTION
                    DistrictId = RobotWarehouseId + "-D" + random.Next(0, parameters.NumberOfDistricts).ToString();
                    // get the client ID by last name 60% of the times, and from a remote warehouse 15% of the time.
                    var LastNameInfoOrder = Support.CustomerByNameOrId(random, DistrictId, parameters.Constant, parameters.IsDebugTest, parameters.CustomersPerDistrict);
                    CustomerId = LastNameInfoOrder.Item1;
                    ByLastName = LastNameInfoOrder.Item2; op = new OrderStatus
                    {
                        CustomerId = CustomerId,
                        ByLastName= ByLastName
                    };
                    break;
                case BenchmarkOperation.Delivery:
                    // RUNNING DELIVERY TRANSACTION
                    op = new Delivery
                    {
                        WarehouseId = RobotWarehouseId,
                        DeliveryDateTime = DateTime.Now,
                        CarrierId = random.Next(0, 9).ToString().PadLeft(Support.carrierStringSize, '0'),
                        NumberOfDistricts = parameters.NumberOfDistricts
                    };
                    break;
                case BenchmarkOperation.StockLevel:
                    // RUNNING STOCK LEVEL TRANSACTION
                    var districtId = Support.createDistrictId(context.RobotNumber % parameters.NumberOfDistricts, RobotWarehouseId);
                    var threshold = random.Next(10, 20);
                    op = new StockLevel
                    {
                        WarehouseId = RobotWarehouseId,
                        DistrictId = districtId,
                        Threshold = threshold,
                        ItemsPerBucket = parameters.NumberOfItems / parameters.ItemGrainBuckets
                    };
                    break;
                default:
                    throw new System.ArgumentException($"Invalid benchmark operation.", $"TransactionType: {TransactionType}");
            }


            context.Trace($"Waiting for operation {TransactionType} to complete.");
            return operationsClientContext.Perform(op);
        }
    }
}
