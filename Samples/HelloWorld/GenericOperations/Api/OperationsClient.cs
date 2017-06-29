using Operations.Implementation;
using Orleans;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Operations 
{
    /// <summary>
    /// A static class that serves as an entry point to operations functionality on the client.
    /// </summary>
    public static class OperationsClient
    {
       public static IContext GetContext(bool allTransactionsDisabled = false)
        {
            return new Context()
            {
                GrainFactory = GrainClient.GrainFactory,
                IsClient = true,
                Settings = new Implementation.Settings()
                {
                    AllTransactionsDisabled = allTransactionsDisabled
                }
            };
        }
    }
}
