using GeoBenchmarks.Operations.Implementation;
using Orleans;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GeoBenchmarks.Operations 
{
    /// <summary>
    /// A static class that serves as an entry point to operations functionality on the client.
    /// </summary>
    public static class OperationsClient
    {
       public static IContext GetContext(GrainImplementations grainImplementation)
       { 
            return new Context()
            {
                GrainFactory = GrainClient.GrainFactory,
                IsClient = true,
                Settings = new Implementation.Settings()
                {
                    Implementation = grainImplementation
                }
            };
        }

        public static IContext GetContext(GrainImplementations grainImplementation, IGrainFactory grainFactory)
        {
            return new Context()
            {
                GrainFactory = grainFactory,
                IsClient = true,
                Settings = new Implementation.Settings()
                {
                    Implementation = grainImplementation
                }
            };
        }
    }
}
