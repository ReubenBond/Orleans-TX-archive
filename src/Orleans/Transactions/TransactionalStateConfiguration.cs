namespace Orleans.Transactions
{
    public class TransactionalStateConfiguration
    {
        public TransactionalStateConfiguration(string storageProviderName, string stateName)
        {
            this.StorageProviderName = storageProviderName;
            this.StateName = stateName;
        }

        public string StorageProviderName { get; }
        public string StateName { get; }
    }
}
