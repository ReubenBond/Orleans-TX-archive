using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TPCC.Operations.Order;

namespace TPCC.Operations
{

    public static class Support
    {
        public static int orderStringSize = 5;
        public static int warehouseIdStringSize = 2;
        public static int districtIdStringSize = 1;
        public static int itemIdStringSize = 5;
        public static int itemBucketIdStringSize = itemIdStringSize - 1;
        public static int customerdStringSize = 4;
        public static int maxCustomerDataLength = 500;
        public static int carrierStringSize = 1;
        public static int numberOfOrdersForStockLevel = 20;



        public static int NURand(Random localRandom, int C, int A, int X, int Y)
        {
            int fst = localRandom.Next(0, A + 1);
            int snd = localRandom.Next(X, Y + 1);
            return ((fst | snd + C) % (Y - X + 1) + X);
        }

        // returns, for a given input ItemBucketId,
        // the item that contains its info.
        public static string getItemBucket(string ItemId, int ItemsPerBucket)
        {
            int bucketNumber = Convert.ToInt32(ItemId.Substring(ItemId.Length - itemIdStringSize)) / ItemsPerBucket;
            return "IB" + bucketNumber.ToString().PadLeft(itemBucketIdStringSize, '0');
        }

        // returns, for a given input item and warehouse,
        // the stockbucketId that contains its stock info.
        public static string getStockBucket(string ItemId, int ItemsPerBucket, string warehouseId)
        {
            int bucketNumber = Convert.ToInt32(ItemId.Substring(ItemId.Length - itemIdStringSize)) / ItemsPerBucket;
            return warehouseId + "-SB" + bucketNumber.ToString().PadLeft(itemBucketIdStringSize, '0');
        }

        public static string createItemIdFromNumber(int itemNumber)
        {
            return "I" + itemNumber.ToString().PadLeft(Support.itemIdStringSize, '0');
        }

        public static string createItemBucketIdFromNumber(int bucketNumber)
        {
            return "IB" + bucketNumber.ToString().PadLeft(Support.itemBucketIdStringSize, '0');
        }

        public static string createStockBucketIdFromNumber(int bucketNumber, string warehouseId)
        {
            return warehouseId + "-SB" + bucketNumber.ToString().PadLeft(Support.itemBucketIdStringSize, '0');
        }
       

        public static string createCustomerId(int CustomerNumber, string districtId)
        {
            return districtId + "-C" + CustomerNumber.ToString().PadLeft(Support.customerdStringSize, '0');
        }

        public static string createCustomerListId(string districtId, string LastNameInit)
        {// e.g. W00-D0-CL-XXX 
            return districtId + "-CL-" + LastNameInit;
        }

        public static string generateRandomCustomerId(bool IsDebugTest, int CustomersPerDistrict, Random localrandom, int Constant, string DistrictId)
        {
            int CustomerNumber;
            if (IsDebugTest) //chose customer uniformly at random.
            {
                CustomerNumber = localrandom.Next(0, CustomersPerDistrict - 1);
            }
            else
            {
                CustomerNumber = Support.NURand(localrandom, Constant, 1023, 0, CustomersPerDistrict -1);
            }
            return createCustomerId(CustomerNumber, DistrictId);
        }

        public static string getCustomerNumberFromId(string CustomerId)
        {
            return CustomerId.Substring(CustomerId.Length - customerdStringSize);
        }

        // return, with "probability", a different warehouse Id than "localWarehouseId,
        // for a given NumberOfWarehouses
        public static string getRandomWarehouseId(string localWarehouseId, int NumberOfWarehouses, int probability)
        {
            Random random = new Random();
            if (random.Next(1, 101) <= probability)
            {
                int servingWarehouseNumber;
                var warehouseNumber = Support.getWarehouseNumberFromId(localWarehouseId);
                do
                    servingWarehouseNumber = random.Next(0, NumberOfWarehouses);
                while (servingWarehouseNumber == warehouseNumber);
                return Support.createWarehouseId(servingWarehouseNumber);

            }
            else
                return localWarehouseId;
        }

        public static int getWarehouseNumberFromId(string WarehouseId)
        {
            return Convert.ToInt16(WarehouseId.Substring(WarehouseId.Length - warehouseIdStringSize));
        }

        public static int getDistrictNumberFromId(string districtId)
        {
            return Convert.ToInt16(districtId.Substring(districtId.Length - districtIdStringSize));
        }


        public static string createOrderId(string DistrictId, int Ordernumber)
        {
            return DistrictId + "-O" + Ordernumber.ToString().PadLeft(Support.orderStringSize, '0');
        }

        public static string createDistrictId(int districtNumber, string warehouseId)
        {
            return warehouseId + "-D" + districtNumber.ToString().PadLeft(districtIdStringSize, '0');
        }

        public static string createWarehouseId(int warehouseNumber)
        {
            return "W" + warehouseNumber.ToString().PadLeft(warehouseIdStringSize, '0');
        }

        public static string DistrictQueue(string DistrictId)
        {
            return DistrictId + "-NOQ";
        }

        public static string DistrictOrderList(string DistrictId)
        {
            return DistrictId + "-OL";
        }
    }
}