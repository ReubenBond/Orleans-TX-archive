using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Orleans.Concurrency;

namespace Comp.Interfaces
{
    /// <summary>
    /// Stores the collection of messages by a specific user.
    /// </summary>
    public interface IMessageContainerGrain : Orleans.IGrainWithStringKey
    {
        //[ReadOnly]  not public! not sure why.
        Task<List<UserMessage>> GetMessages();

        Task<bool> AddMessage(UserMessage message);
        Task<bool> RemoveMessage(DateTime id);

        Task<bool> SubscribeToMessages(IMessageObserver observer);
        Task<bool> UnsubscribeFromMessages(IMessageObserver observer);

    }
}
