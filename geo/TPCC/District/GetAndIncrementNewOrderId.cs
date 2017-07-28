//using GeoBenchmarks.Operations;
//using System;
//using System.Collections.Generic;
//using System.Linq;
//using System.Text;
//using System.Threading.Tasks;

//namespace TPCC.Operations.District
//{
//    [Serializable]
//    public class GetAndIncrementNewOrderId : DistrictOperation, IMixedOperation<DistrictState, int>
//    {
//        public int Execute(DistrictState state)
//        {
//            var CurrrentNextOrderId = state.NextOrderId;
//            state.NextOrderId += 1;

//            return CurrrentNextOrderId;
//        }
//    }
//}