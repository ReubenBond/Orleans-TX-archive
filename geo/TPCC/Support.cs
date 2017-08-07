using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations
{

    public static class Support
    {
        public static int warehouseIdStringSize = 2;
        public static int districtIdStringSize = 1;
        public static int itemIdStringSize = 5;
        public static int stockBucketIdStringSize = itemIdStringSize - 1;
        public static int customerdStringSize = 4;



        public static int NURand(int C, int A, int X, int Y)
        {
            Random rnd = new Random();
            int fst = rnd.Next(0, A + 1);
            int snd = rnd.Next(X, Y + 1);
            return ((fst | snd + C) % (Y - X + 1) + X);
        }

        // returns, for a given input ItemId,
        // the stockbucketId that contains its stock info.
        public static string getStockBucketForItem(string ItemId, int NumberOfBuckets)
        {
            string warehouseId = ItemId.Substring(0, warehouseIdStringSize + 1);
            int bucketNumber = Convert.ToInt16(ItemId.Substring(ItemId.Length - itemIdStringSize)) / NumberOfBuckets;
            return warehouseId + "-SB" + bucketNumber.ToString().PadLeft(stockBucketIdStringSize, '0');
        }
        public static string createItemIdFromNumber(int itemNumber, string warehouseId)
        {
            return warehouseId + "-I" + itemNumber.ToString().PadLeft(Support.itemIdStringSize, '0');
        }
    }
}