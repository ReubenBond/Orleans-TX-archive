
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Operations
{

    /// <summary>
    /// An operation that targets a storage record.
    /// </summary>
    public interface IStorageOperation : IOperation
    {
        /// <summary>
        /// The key used to locate the storage record
        /// </summary>
        string Key { get; }

        bool CommutesWith(IStorageOperation op);
    }

    /// <summary>
    /// An operation that targets a typed storage record.
    /// </summary>
    public interface IStorageOperation<T> : IStorageOperation
    {      
    }


    [Serializable]
    public abstract class StorageOperation<T> : IStorageOperation<T>
    {
        public abstract string Key { get; }

        public virtual bool CommutesWith(IStorageOperation op)
        {
            if (op is IStorageOperation<T> x)
            {
                return Key != x.Key;
            }
            else
            {
                return true;
            }
        }
    }

 
   
}
