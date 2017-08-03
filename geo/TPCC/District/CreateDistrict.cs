using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations.District
{
    [Serializable]
    public class CreateDistrict : DistrictOperation, IMixedOperation<DistrictState, bool>
    {
        public string Name;
        public string Street1;
        public string Street2;
        public string City;
        public string State;
        public string Zip;
        public double Tax;
        public double Balance;
        public int NextOrderId;

        public bool Execute(DistrictState state)
        {
            state.Name = Name;
            state.Street1 = Street1;
            state.Street2 = Street2;
            state.City = City;
            state.State = State;
            state.Zip = Zip;
            state.Tax = Tax;
            state.YTD = Balance;
            state.NextOrderId = NextOrderId;
            state.NewOrders = new List<string>();

            return true;
        }
    }
}