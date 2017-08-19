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

        /// <summary>
        /// Specifies that we require this transfer to be atomic.
        /// </summary>
        public bool IsTransactional => true;

        public async Task<Tuple<bool, string>> Execute(IContext context)
        {
            Task<Tuple<bool, CustomerInfo, string>> GetCustomerInfoTask = context.Perform(new Customer.NewPayment()
            {
                CustomerId = CustomerId,
                Amount = Amount
            });
            Task<Tuple<bool, string, string, string, string, string, string>> GetDistrictInfoTask = context.Perform(new District.NewPayment()
            {
                DistrictId = DistrictId,
                Amount = Amount
            });
            Task<Tuple<bool, string, string, string, string, string, string>> GetWarehouseInfoTask = context.Perform(new Warehouse.NewPayment()
            {
                WarehouseId = WarehouseId,
                Amount = Amount
            });
            Tuple<bool, CustomerInfo, string> CustomerInfo = await GetCustomerInfoTask;
            if (GetCustomerInfoTask.IsFaulted)
                throw GetCustomerInfoTask.Exception;
            Tuple<bool, string, string, string, string, string, string> DistrictInfo = await GetDistrictInfoTask;
            if (GetDistrictInfoTask.IsFaulted)
                throw GetDistrictInfoTask.Exception;
            Tuple<bool, string, string, string, string, string, string> WarehouseInfo = await GetWarehouseInfoTask;
            if (GetWarehouseInfoTask.IsFaulted)
                throw GetWarehouseInfoTask.Exception;

            var HistoryCreationTask = context.Perform(new Operations.History.CreateHistoryLine()
            {
                HistoryId = DistrictId + "-H" + Support.getCustomerNumberFromId(CustomerId),
                HistoryAmount = Amount,
                HistoryData = WarehouseInfo.Item2 + "    " + DistrictInfo.Item2,
                isInit = false
            });
            await HistoryCreationTask;
            if (HistoryCreationTask.IsFaulted)
                throw HistoryCreationTask.Exception;


            return new Tuple<bool, string>(true, $"Payment transaction succesfully executed for customer {CustomerId}");
        }

        public async Task Invoke(IContext context)
        {
            await context.Perform(this);
        }
    }
}