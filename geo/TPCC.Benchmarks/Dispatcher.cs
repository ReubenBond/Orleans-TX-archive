using GeoBenchmarks.Common;
using Operations;
using Operations.Implementation;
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

        private readonly BaseParameters parameters;
        private readonly Random random;
        private readonly IContext operationsClientContext;
        private readonly int warehouse;

        public Dispatcher(BaseParameters parameters, Random random, int warehouse)
        {
            this.parameters = parameters;
            this.random = random;
            this.warehouse = warehouse;
            this.operationsClientContext = GetOperationsContext(parameters);        
        }

        public static IContext GetOperationsContext(BaseParameters parameters)
        {
            var c = OperationsClient.GetContext(parameters.Implementation);
            c.PartitionOracle = GetPartitionOracle(parameters);
            return c;
        }

        public static IPartitionOracle GetPartitionOracle(BaseParameters parameters)
        {
            return PartitionModeSelector.GetPartitionOracle(parameters);
        }

        public BenchmarkOperation getTPCCTransaction()
        {
            if (parameters.BenchmarkOperation == BenchmarkOperation.OfficialMix)
            {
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
            if (parameters.BenchmarkOperation == BenchmarkOperation.OfficialMixNoStockLevel)
            {
                // Replace Stock Level transactions by new order.
                int randomNumber = random.Next(0, 100);
                if (randomNumber <= 42) // 42% of payment transactions
                    return BenchmarkOperation.Payment;
                if (randomNumber <= 92) // 50% of new order transactions
                    return BenchmarkOperation.NewOrder;
                if (randomNumber <= 96) // 4% of orderstatus
                    return BenchmarkOperation.OrderStatus;
                return BenchmarkOperation.Delivery;
            }

            return parameters.BenchmarkOperation;
        }

        public struct Response
        {
            public bool Successful;
            public string Message;
            public BenchmarkOperation TransactionType;
            public int StorageOperations;
            public int ComposedOperations;
        }

        public async Task<Response> SelectAndExecute(ITracingRobotContext context)
        {
            try
            {
                BenchmarkOperation TransactionType = getTPCCTransaction();

                operationsClientContext.ResetCounters();

                var result =  await Execute(context, TransactionType);

                operationsClientContext.GetCounters(out result.StorageOperations, out result.ComposedOperations);

                return result;
            }
            catch (Exception e)
            {
                // unwrap if necessary
                if (e.InnerException is NewOrderException
                    || e.InnerException is Operations.CustomerList.NoSuchCustomerException
                    || e.InnerException is TimeoutException)
                {
                    throw e.InnerException;
                }
                else
                {
                    throw e;
                }
            }
        }

        private async Task<Response> Execute(ITracingRobotContext context, BenchmarkOperation transactionType)
        {
            string HomeWarehouseId = Support.createWarehouseId(context.RobotNumber % parameters.NumberOfWarehouses);

            ITracingRobotContext tracer = parameters.TraceFlags.Contains(BaseParameters.TraceRequestLoops) ? context : null;

            // trace context of operations
            if (parameters.TraceFlags.Contains(BaseParameters.TraceAllOperations)
                || (parameters.TraceFlags.Contains(BaseParameters.TraceSampledOperations) && random.Next(parameters.OperationTraceSampling) == 0))
            {
                operationsClientContext.TraceContext = context.Id;
            }
            else
            {
                operationsClientContext.TraceContext = null;
            }

            switch (transactionType)
            {
                // RUNNING NEW ORDER TRANSACTION
                case BenchmarkOperation.NewOrder:
                    {
                        // Define the parameters of this new order transaction.

                        // define if the transaction will abort.
                        bool mustAbort = random.Next(1, 100) == 1;

                        // districtId
                        string DistrictId = HomeWarehouseId + "-D" + random.Next(0, parameters.NumberOfDistricts).ToString();

                        // Customer ID (concatenate the district Id to a number between 1 and 3000,
                        // and add zero padding to make it four digit.
                        string CustomerId = Support.generateRandomCustomerId(parameters.IsDebugTest, parameters.CustomersPerDistrict, random, DistrictId, parameters.RandomSeed);

                        // Order Lines and isLocal
                        DateTime NewOrderDateTime = DateTime.Now;
                        Tuple<List<OrderLine>, bool> Result = OrderUtils.CreateOrderLines(0, random, parameters.IsDebugTest, parameters.NumberOfItems, false, HomeWarehouseId, DistrictId, CustomerId, NewOrderDateTime, parameters.NumberOfWarehouses, parameters.AvoidDeadlocks, parameters.RandomSeed);
                        List<OrderLine> OrderLines = Result.Item1;
                        bool IsLocal = Result.Item2;

                        tracer?.Trace($"Issuing NewOrderTransaction " +
                                $"with WarehouseId {HomeWarehouseId}," +
                                $"DistrictId {DistrictId}," +
                                $"CustomerId {CustomerId}," +
                                $"OrderLineCount {OrderLines.Count}," +
                                $"NewOrderDateTime {NewOrderDateTime}," +
                                $"MustAbort {mustAbort}," +
                                $"AvoidDeadlocks {parameters.AvoidDeadlocks}," +
                                $".");
                            //foreach (OrderLine o in OrderLines)
                            //{
                            //    tracer?.Trace($"OrderLine: {o.ItemId}, OrderLineId {o.OrderLineId}, Quantity {o.Quantity}, SupplyingWarehouseId {o.SupplyingWarehouseId}, EntryDate {o.EntryDate}");
                            //}
                       
                        // create a new order transaction with the parameters just created
                        var resulttask = operationsClientContext.Perform(new NewOrder(
                            HomeWarehouseId, DistrictId, CustomerId, OrderLines,
                            IsLocal, 0, mustAbort, parameters.AvoidDeadlocks));

                        tracer?.Trace($"Waiting for operation {transactionType} to complete.");

                        try
                        {
                            var result = await resulttask;
                            return new Response()
                            {
                                Successful = true,
                                Message = $"NewOrder {result.OrderId} successful",
                                TransactionType = transactionType
                            };
                        }
                        catch (Exception e)
                        {
                            // unwrap if necessary
                            if (e.InnerException is NewOrderException)
                                throw e.InnerException;
                            else
                                throw e;
                        }

                    }

                case BenchmarkOperation.Payment:
                    {
                        // RUNNING PAYMENT TRANSACTION
                        bool IsLocal = true;
                        string DistrictId = HomeWarehouseId + "-D" + random.Next(0, parameters.NumberOfDistricts).ToString();

                        // get the client ID by last name 60% of the times, and from a remote warehouse 15% of the time.
                        var LastNameInfo = Support.CustomerByNameOrId(random, DistrictId, parameters.IsDebugTest, parameters.CustomersPerDistrict, parameters.RandomSeed);
                        string CustomerId = LastNameInfo.Item1;
                        bool ByLastName = LastNameInfo.Item2;
                        // the customer ID must be selected from the warehouse local to the Robot.
                        // Update the warehouse: use remote warehouse and district 15% of times.
                        string WarehouseId = Support.getRandomWarehouseId(HomeWarehouseId, parameters.NumberOfWarehouses, 15);
                        // update the district id to be related to the new selected warehouse.
                        if (HomeWarehouseId != WarehouseId)
                        {
                            DistrictId = Support.createDistrictId(Support.getDistrictNumberFromId(DistrictId), HomeWarehouseId);
                            IsLocal = false;
                        }

                        double AmountPayed = (double)random.Next(1, 5000);
                        DateTime PaymentDate = DateTime.Now;
                        var op = new Payment
                        {
                            WarehouseId = WarehouseId,
                            DistrictId = DistrictId,
                            CustomerId = CustomerId,
                            Amount = AmountPayed,
                            PaymentDate = PaymentDate,
                            IsLocal = IsLocal,
                            ByLastName = ByLastName,
                            AvoidDeadlocks = parameters.AvoidDeadlocks
                        };

                        tracer?.Trace($"Issuing PAYMENT transaction " +
                                $"with WarehouseId {WarehouseId}," +
                                $"DistrictId {DistrictId}," +
                                $"CustomerId {CustomerId}," +
                                $"AmountPayed {AmountPayed}," +
                                $"PaymentDate {PaymentDate}," +
                                $"ByLastName {ByLastName}," +
                                $"{IsLocal} IsLocal," +
                                $"AvoidDeadlocks {parameters.AvoidDeadlocks}," +
                                $".");
                       
                        var resulttask = operationsClientContext.Perform(op);

                        tracer?.Trace($"Waiting for operation {transactionType} to complete.");

                        var result = await resulttask;

                        return new Response()
                        {
                            Successful = result.Item1,
                            Message = result.Item2,
                            TransactionType = transactionType
                        };
                    }

                case BenchmarkOperation.OrderStatus:
                    {
                        // RUNNING ORDER STATUS TRANSACTION
                        string DistrictId = HomeWarehouseId + "-D" + random.Next(0, parameters.NumberOfDistricts).ToString();
                        // get the client ID by last name 60% of the times, and from a remote warehouse 15% of the time.
                        var LastNameInfoOrder = Support.CustomerByNameOrId(random, DistrictId, parameters.IsDebugTest, parameters.CustomersPerDistrict, parameters.RandomSeed);
                        string CustomerId = LastNameInfoOrder.Item1;
                        bool ByLastName = LastNameInfoOrder.Item2;

                        var resulttask = operationsClientContext.Perform(new OrderStatus
                        {
                            WarehouseId = HomeWarehouseId,
                            DistrictId = DistrictId,
                            CustomerId = CustomerId,
                            ByLastName = ByLastName
                        });

                        tracer?.Trace($"Waiting for operation {transactionType} to complete.");

                        var result = await resulttask;

                        return new Response()
                        {
                            Successful = true,
                            Message = $"OrderStatus correctly finished for order: {result.LatestOrder.OrderId}",
                            TransactionType = transactionType
                        };
                    }

                case BenchmarkOperation.Delivery:
                    {
                        // RUNNING DELIVERY TRANSACTION
                        var resulttask = operationsClientContext.Perform(new Delivery
                        {
                            WarehouseId = HomeWarehouseId,
                            DeliveryDateTime = DateTime.Now,
                            CarrierId = random.Next(0, 9).ToString().PadLeft(Support.carrierStringSize, '0'),
                            NumberOfDistricts = parameters.NumberOfDistricts,
                            AvoidDeadlocks = parameters.AvoidDeadlocks
                        });

                        tracer?.Trace($"Waiting for operation {transactionType} to complete.");

                        var result = await resulttask;

                        return new Response()
                        {
                            Successful = (result.Count == parameters.NumberOfDistricts),
                            Message = $"Delivered orders from {result.Count} out of {parameters.NumberOfDistricts} districts.",
                            TransactionType = transactionType
                        };
                    }

                case BenchmarkOperation.StockLevel:
                    {
                        // RUNNING STOCK LEVEL TRANSACTION
                        var districtId = Support.createDistrictId(context.RobotNumber % parameters.NumberOfDistricts, HomeWarehouseId);
                        var threshold = random.Next(10, 20);

                        var resulttask = operationsClientContext.Perform(new StockLevel
                        {
                            WarehouseId = HomeWarehouseId,
                            DistrictId = districtId,
                            Threshold = threshold,
                            NumSegments = parameters.Segments,
                            AvoidDeadlocks = parameters.AvoidDeadlocks
                        });

                        tracer?.Trace($"Waiting for operation {transactionType} to complete.");

                        var result = await resulttask;

                        return new Response()
                        {
                            Successful = result.Item1,
                            Message = result.Item2,
                            TransactionType = transactionType
                        };
                    }

                default:
                    throw new System.ArgumentException($"Invalid benchmark operation.", $"TransactionType: {transactionType}");
            }
        }
    }
}
