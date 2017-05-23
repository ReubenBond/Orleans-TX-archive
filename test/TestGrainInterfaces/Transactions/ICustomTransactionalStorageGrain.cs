using Orleans;
using Orleans.EventSourcing.Transactions;
using Orleans.Runtime;
using Orleans.Transactions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using System.Text;
using System.Threading.Tasks;

namespace UnitTests.GrainInterfaces
{
    public interface ICustomTransactionalStorageGrain<S, E> : IGrainWithGuidKey, ICustomTransactionalStorage<S, E>
        where S : class, new()
        where E : class
    {
 

    }
}


     