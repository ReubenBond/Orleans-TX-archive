using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GeoBenchmarks.Operations;

namespace Transfer.Operations.Account
{
    /// <summary>
    /// Queries the current balance of an account.
    /// </summary>
    [Serializable]
    public class BalanceInquiry : AccountOperation, IReadOperation<AccountState, int>
    {
        /// <summary>
        /// The definition of this operation
        /// </summary>
        public int Execute(AccountState state)
        {
            return state.Balance;
        }
    }
}
