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

        public static string[] LastNames = { "BAR", "OUGHT", "ABLE", "PRI", "PRES", "ESE", "ANTI", "CALLY", "ATION", "EING" };

        public static string createCustomerLastName(int CustomerNumber)
        {
            string LastNameCode = CustomerNumber.ToString().PadLeft(3, '0');
            return LastNames[Convert.ToInt16(LastNameCode.Substring(0, 1))] +
                                LastNames[Convert.ToInt16(LastNameCode.Substring(1, 1))] +
                                LastNames[Convert.ToInt16(LastNameCode.Substring(2, 1))];
        }

        public static Tuple<string,string> getCustomerListAndLastName(string DistrictAndLastName)
        {
            string DistrictId = getDistrictIdFromString(DistrictAndLastName);
            string LastName = DistrictAndLastName.Substring(DistrictId.Length + 1); // +1 because of the "-"
            string LastNameInit = null;
            foreach (string init in LastNames)
            {
                if (LastName.StartsWith(init))
                {
                    LastNameInit = init;
                    break;
                }
            }
            return new Tuple<string,string>(createCustomerListId(DistrictId, LastNameInit), LastName);
        }

        public static Tuple<string, bool> CustomerByNameOrId(Random random, string DistrictId, int Constant, bool IsDebugTest, int CustomersPerDistrict )
        {
            bool ByLastName;
            string CustomerId;

            if ((!IsDebugTest) && (random.Next(0, 100) < 60))
            {
                ByLastName = true;
                int RandomNumber = Support.NURand(random, Constant, 255, 0, 999);
                string RandomLastname = Support.createCustomerLastName(RandomNumber);
                CustomerId = DistrictId + "-" + RandomLastname;
            }
            else
            {
                ByLastName = false;
                CustomerId = Support.generateRandomCustomerId(IsDebugTest, CustomersPerDistrict, random, Constant, DistrictId);

            }
            return new Tuple<string, bool>(CustomerId, ByLastName);
        }

        public static string getDistrictIdFromString(string Input)
        {
            return Input.Substring(0, districtIdStringSize + warehouseIdStringSize + 3);
        }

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
            if (NumberOfWarehouses == 1)
                return localWarehouseId;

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