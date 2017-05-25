namespace Orleans.EventSourcing.Transactions
{
    public class TransactionalJournaledStateConfiguration
    {
        public TransactionalJournaledStateConfiguration(string logConsistencyProviderName, string storageProviderName, string stateName)
        {
            this.LogConsistencyProviderName = logConsistencyProviderName;
            this.StorageProviderName = storageProviderName;
            this.StateName = stateName;
        }

        public string LogConsistencyProviderName { get; }
        public string StorageProviderName { get; }
        public string StateName { get; }
    }
}
