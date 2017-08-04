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
    public class SetBalance : AccountOperation, IUpdateOperation<AccountState>
    {
        /// <summary>
        /// The amount which we want to deposit
        /// </summary>
        public int Amount { get; set; }

        public void Execute(AccountState state)
        {
            state.Balance = Amount;
        }
    }
}