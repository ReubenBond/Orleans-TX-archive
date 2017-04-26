using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Comp.Interfaces;
using Orleans;
using Orleans.Providers;

namespace Comp.Grains
{

    /// <summary>
    /// Stores the collection of messages by a specific user.
    /// </summary>
    [StorageProvider(ProviderName = "LocalStore")]
    class MessageContainerGrain : Grain<List<UserMessage>>, IMessageContainerGrain
    {

        HashSet<IMessageObserver> MessageObservers = new HashSet<IMessageObserver>();

        public Task<List<UserMessage>> GetMessages()
        {
            return Task.FromResult(State);
        }
 

        public async Task<bool> AddMessage(UserMessage message)
        {
           
            State.Add(message);

            var savetask = WriteStateAsync();

            foreach (var o in MessageObservers)
                o.ReceiveMessage(message);

            await savetask;

            return true;
        }

        public async Task<bool> RemoveMessage(DateTime id)
        {
            var removed = State.RemoveAll(new Predicate<UserMessage>((msg) => msg.Id.Equals(id)));

            await WriteStateAsync();

            return  removed > 0;
        }


        public Task<bool> SubscribeToMessages(IMessageObserver observer)
        {
            return Task.FromResult(MessageObservers.Add(observer));
        }

        public Task<bool> UnsubscribeFromMessages(IMessageObserver observer)
        {
            return Task.FromResult(MessageObservers.Remove(observer));
        }
    }
    
}
