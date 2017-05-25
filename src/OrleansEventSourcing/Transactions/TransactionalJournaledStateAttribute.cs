using System;

namespace Orleans.EventSourcing.Transactions
{
    [AttributeUsage(AttributeTargets.Parameter)]
    public class TransactionalJournaledStateAttribute : Attribute
    {
        public string LogConsistencyProviderName { get; set; }
        public string StorageProviderName { get; set; }
        public string StateName { get; }
    }
}
