using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations.Stock
{
    [Serializable]
    public class UpdateStock : StockOperation, IMixedOperation<StockState, Tuple<bool, string, string>>
    {
        public string DistrictId { get; set; }
        public int Quantity { get; set; }

        public Tuple<bool, string, string> Execute(StockState state)
        {
            int DistrictNumber=1000;
            try
            {
                state.ItemStock -= this.Quantity;
                if (state.ItemStock < 10)
                {
                    state.ItemStock += 91;
                }
                DistrictNumber = Convert.ToInt32(DistrictId[DistrictId.Length - 1].ToString());
                return new Tuple<bool, string, string>(true, state.StockData, state.StockInfoPerDistrict.ElementAt(DistrictNumber));
            }
            catch (Exception e)
            {

                return new Tuple<bool, string, string>(false, e.ToString(), DistrictNumber.ToString());
            }
        }
    }
}