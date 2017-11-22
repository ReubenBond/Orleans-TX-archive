using GeoBenchmarks.Operations;
using Orleans.Concurrency;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TPCC.Operations.Customer;

namespace TPCC.Operations
{
    [Serializable, Immutable]
    public class Payment : IComposedOperation<Tuple<bool, string>>
    {
        public string WarehouseId { get; set; }
        public string DistrictId { get; set; }
        public string CustomerId { get; set; }
        public double Amount { get; set; }
        public DateTime PaymentDate { get; set; }
        public bool IsLocal { get; set; }
        public bool ByLastName { get; set; }
        public bool AvoidDeadlocks { get; set; }

        public ExecutionMode RequiredMode => ExecutionMode.Serializable;

        public async Task<Tuple<bool, string>> Execute(IContext context)
        {

            // get information from the district
            Task<Tuple<string, string, string, string, string, string>> GetDistrictInfoTask = context.Perform(new District.NewPayment()
            {
                DistrictId = DistrictId,
                Amount = Amount
            });
            if (AvoidDeadlocks)
                await GetDistrictInfoTask;


            Task<Tuple<string, string, string, string, string, string>> GetWarehouseInfoTask = context.Perform(new Warehouse.NewPayment()
            {
                WarehouseId = WarehouseId,
                Amount = Amount
            });
            if (AvoidDeadlocks)
                await GetWarehouseInfoTask;

            //update the customer's information with the payment info.
            // get the customer's information
            if (ByLastName) // the passed customer id is of the form W00-D0-lastname
            {
                Tuple<string, string> ListIdAndLastName = Support.getCustomerListAndLastName(CustomerId);

                var lookupResult = await context.Perform(new CustomerList.GetCustomerIdFromLastName
                    {
                        CustomerListId = ListIdAndLastName.Item1,
                        LastName = ListIdAndLastName.Item2
                    });
                
                
                if (lookupResult != null)
                {
                    CustomerId = lookupResult;
                }
                else
                { 
                  // the lastname does not exist: frequent when few customers.
                  // just use the input customer ID.
                }
            }

            Task<Tuple<CustomerInfo, string>> GetCustomerInfoTask = context.Perform(new Customer.NewPayment()
            {
                CustomerId = CustomerId,
                Amount = Amount
            });
            Tuple<CustomerInfo, string> CustomerInfo = await GetCustomerInfoTask;
            Tuple<string, string, string, string, string, string> DistrictInfo = await GetDistrictInfoTask;
            Tuple<string, string, string, string, string, string> WarehouseInfo = await GetWarehouseInfoTask;
            await context.Perform(new Operations.History.CreateHistoryLine()
            {
                HistoryId = DistrictId + "-H" + Support.getCustomerNumberFromId(CustomerId),
                HistoryAmount = Amount,
                HistoryData = WarehouseInfo.Item2 + "    " + DistrictInfo.Item2,
                isInit = false
            });
            return new Tuple<bool, string>(true, $"Payment transaction succesfully executed for customer {CustomerId}");
        }
    }
}