using System;

namespace Orleans.Transactions
{
    [AttributeUsage(AttributeTargets.Parameter)]
    public class TransactionalStateAttribute : Attribute
    {
        public string StorageProviderName { get; }
        public string StateName { get; }

        public TransactionalStateAttribute(string storageProviderName = null, string stateName = null)
        {
            this.StorageProviderName = storageProviderName;
            this.StateName = stateName;
        }
    }
}
