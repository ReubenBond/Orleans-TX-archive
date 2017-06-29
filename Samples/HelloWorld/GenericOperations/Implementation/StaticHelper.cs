using Orleans;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Operations.Implementation
{
    internal static class StaticHelper
    {
        public static void SetGrainFactory(IGrainFactory factory)
        {
            gf = factory;
        }

        // not actually quite correct.. must fix later
        private static IGrainFactory gf;

        public static IGrainFactory GetGrainFactory()
        {
            return GrainClient.GrainFactory ?? gf;
        }

        public static bool OnClient => GrainClient.GrainFactory != null;

    }
}
