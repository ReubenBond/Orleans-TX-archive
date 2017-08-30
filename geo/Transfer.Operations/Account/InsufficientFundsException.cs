using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Runtime.Serialization;

namespace Transfer.Operations.Account
{
    /// <summary>
    /// Signifies that the account could not be charged with the specified amount.
    /// </summary>
    [Serializable]
    public class InsufficientFundsException : Exception
    {
        public int Balance { get; private set; }
        public int Amount { get; private set; }

        public InsufficientFundsException(int balance, int amount) : base($"Amount {amount} exceeds balance {balance}")
        {
            this.Balance = balance;
            this.Amount = amount;
        }
         
#if !NETSTANDARD
        public InsufficientFundsException(SerializationInfo info, StreamingContext context)
            : base(info, context)
        {
            this.Balance = info.GetInt32(nameof(this.Balance));
            this.Amount = info.GetInt32(nameof(this.Amount));
        }

        public override void GetObjectData(SerializationInfo info, StreamingContext context)
        {
            base.GetObjectData(info, context);
            info.AddValue(nameof(this.Balance), this.Balance);
            info.AddValue(nameof(this.Amount), this.Amount);
        }
#endif
    }
}
