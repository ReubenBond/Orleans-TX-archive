using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Transfer.Operations.Account
{
    /// <summary>
    /// Deposits money into an account.
    /// </summary>
    [Serializable]
    public class GetBalance : AccountOperation, IReadOperation<AccountState, int>
    {
        public int Execute(AccountState state)
        {
            return state.Balance;
        }
    }
}