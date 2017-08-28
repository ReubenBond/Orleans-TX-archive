using GeoBenchmarks.Operations;
using Orleans.Concurrency;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations.District
{
    [Serializable, Immutable]
    public class CreateDistrict : DistrictOperation, IUpdateOperation<DistrictState>
    {
        public string Name { get; set; }
        public string Street1 { get; set; }
        public string Street2 { get; set; }
        public string City { get; set; }
        public string State { get; set; }
        public string Zip { get; set; }
        public double Tax { get; set; }
        public double Balance { get; set; }
        public int NextOrderId { get; set; }

        public void Execute(DistrictState state)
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
        }
    }
}