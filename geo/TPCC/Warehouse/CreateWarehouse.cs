using GeoBenchmarks.Operations;
using Orleans.Concurrency;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations.Warehouse
{
    [Serializable, Immutable]
    public class CreateWarehouse : WarehouseOperation, IMixedOperation<WarehouseState, bool>
    {
        public string Name { get; set; }
        public string Street1 { get; set; }
        public string Street2 { get; set; }
        public string City { get; set; }
        public string State { get; set; }
        public string Zip { get; set; }
        public double Tax { get; set; }
        public double Balance { get; set; }

        public bool Execute(WarehouseState state)
        {
            state.Name = Name;
            state.Street1 = Street1;
            state.Street2 = Street2;
            state.City = City;
            state.State = State;
            state.Zip = Zip;
            state.Tax = Tax;
            state.YTD = Balance;
            return true;
        }

        public async Task Invoke(IContext context)
        {
            await context.Perform(this);
        }
    }
}