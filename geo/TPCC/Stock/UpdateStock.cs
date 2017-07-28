using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations.Stock
{
    [Serializable]
    public class UpdateStock : StockOperation, IMixedOperation<StockState, Tuple<string, string>>
    {
        public string DistrictId;
        public int Quantity;

        public Tuple<string, string> Execute(StockState state)
        {
            state.ItemStock -= this.Quantity;
            if (state.ItemStock < 10)
            {
                state.ItemStock += 91;
            }
            int DistrictNumber = Convert.ToInt32(DistrictId.ElementAt(DistrictId.Length-1));
            return new Tuple<string, string>(state.StockData, state.StockInfoPerDistrict[DistrictNumber]);
        }
    }
}