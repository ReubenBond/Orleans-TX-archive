using GeoBenchmarks.Common;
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

    /// <summary>
    /// Create Customers, CustomerHistory, and CustomerLists following spec 4.3.3.1
    /// </summary>
    public class InitCustomers : IComposedOperation<int>
    {
        public string WarehouseId { get; set; }
        public int DistrictNumber { get; set; }

        public int Parallelism { get; set; }

        public Parameters Parameters { get; set; }


        public ExecutionMode RequiredMode => ExecutionMode.Causal;

        public async Task<int> Execute(IContext context)
        {
            // create 10 customer lists per district
            var DistrictOrderedLists = new Dictionary<string, SortedList<string, string>>[10];
            for (int i = 0; i < 10; i++)
            {
                DistrictOrderedLists[i] = new Dictionary<string, SortedList<string, string>>();
            }

            var DistrictId = Support.createDistrictId(DistrictNumber, WarehouseId);

            string LastName;
            int LastNameNumber;

            Random rnd = new Random(Parameters.RandomSeed ^ DistrictNumber ^ WarehouseId.GetHashCode());

            var tasklist = new ThrottledTaskList<Task>(Parallelism);

            // create customer and history objects
            for (int customerNumberInDistrict = 0; customerNumberInDistrict < Parameters.CustomersPerDistrict; customerNumberInDistrict++)
            {

                // create the customer's last name.
                if ((customerNumberInDistrict + 1) <= (Parameters.CustomersPerDistrict / 3))
                    LastNameNumber = customerNumberInDistrict;
                else
                    LastNameNumber = Support.NURand(rnd, Math.Abs(Parameters.RandomSeed % 255), 255, 0, 999);

                LastName = Support.createCustomerLastName(LastNameNumber);
                var FirstName = customerNumberInDistrict.ToString().PadLeft(rnd.Next(8, 16), 'F');
                var CustomerId = Support.createCustomerId(customerNumberInDistrict, DistrictId);

                // define the credit limit probability
                string CreditLimitProbability = (rnd.Next(1, 100) <= 10) ? "GC" : "BC";

                // Create the customer Info to be created.
                var CustomerInfo = new Operations.Customer.CustomerInfo
                {
                    LastName = LastName,
                    MiddleName = "OE",
                    FirstName = FirstName,
                    Street1 = 1.ToString().PadLeft(rnd.Next(10, 20), 'S'),
                    Street2 = 2.ToString().PadLeft(rnd.Next(10, 20), 'S'),
                    City = 3.ToString().PadLeft(rnd.Next(10, 20), 'C'),
                    Zip = rnd.Next(0, 9999).ToString().PadLeft(4, '0') + "11111",
                    Phone = customerNumberInDistrict.ToString().PadLeft(16, 'P'),
                    Since = DateTime.Now,
                    Credit = CreditLimitProbability,
                    CreditLimit = 50000.00,
                    Discount = rnd.Next(0, 5) / 10.00,
                    Balance = -10.00,
                    State = "WA"
                };

                // add the customer to the list per lastname:
                var ListForThisCustomer = LastNameNumber / 100;

                // check if there are customers with this last name in the list, otherwise create a new 
                // ordereddict for customers with that last name.
                if (!DistrictOrderedLists[ListForThisCustomer].ContainsKey(LastName))
                    DistrictOrderedLists[ListForThisCustomer].Add(LastName, new SortedList<string, string>());
                DistrictOrderedLists[ListForThisCustomer][LastName].Add(FirstName, CustomerId);

                // create the transactional operation
                var CustomerCreationOp = new Operations.Customer.Create
                {
                    CustomerId = CustomerId,
                    CustomerInfo = CustomerInfo,
                    YTD = 10.00,
                    paymentCount = 1,
                    deliveryCount = 0,
                    Data = customerNumberInDistrict.ToString().PadLeft(rnd.Next(300, 500), 'D'),
                };
                await tasklist.AddAsync(context.Perform(CustomerCreationOp));

                // create the transactional operation for the history
                var HistoryCreationOp = new Operations.History.AddLine
                {
                    HistoryId = WarehouseId + "-D" + DistrictNumber.ToString() + "-H" + customerNumberInDistrict.ToString().PadLeft(Support.customerdStringSize, '0'),
                    HistoryAmount = 10,
                    HistoryData = customerNumberInDistrict.ToString().PadLeft(rnd.Next(12, 24), 'H'),
                };
                await tasklist.AddAsync(context.Perform(HistoryCreationOp));

                //tracer?.Trace($"Creating customer: {warehouseId + "-D" + districtNumber.ToString() + "-C" + customerNumberInDistrict.ToString().PadLeft(Support.customerdStringSize, '0')}");
                //tracer?.Trace($"Creating history: {warehouseId + "-D" + districtNumber.ToString() + "-H" + customerNumberInDistrict.ToString().PadLeft(Support.customerdStringSize, '0')}");
            }

            // create customer list objects
            for (int i = 0; i < 10; i++)
            {
                var customerlists = DistrictOrderedLists[i];
                foreach (var kvp in customerlists)
                {
                    var ListCreationOp = new Operations.CustomerList.Create
                    {
                        InitialEntries = kvp.Value.ToList(),
                        CustomerListId = Support.createCustomerListId(DistrictId, kvp.Key)
                    };
                    await tasklist.AddAsync(context.Perform(ListCreationOp));
                    //tracer?.Trace($"Creating CustomerList {ListCreationOp.Key} containing: {string.Join(" ", ListCreationOp.InitialEntries.Select(p => p.Key + "=" + p.Value))}");
                }
            }

            await Task.WhenAll(tasklist);

            return tasklist.Count;
        }
    }
}