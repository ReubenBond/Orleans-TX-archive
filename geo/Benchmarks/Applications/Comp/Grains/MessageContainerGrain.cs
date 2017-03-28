using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Comp.Interfaces;
using Orleans;

namespace Comp.Grains
{
    

    //[StorageProvider(ProviderName = "MemoryStore")]
    class MessageContainerGrain : Grain, IMessageContainerGrain
    {

        List<UserMessage> Messages = new List<UserMessage>();

        HashSet<IMessageObserver> MessageObservers = new HashSet<IMessageObserver>();

        public Task<List<UserMessage>> GetMessages()
        {
            return Task.FromResult(Messages);
        }
 

        public Task<bool> AddMessage(UserMessage message)
        {
           
            Messages.Add(message);

            foreach (var o in MessageObservers)
                o.ReceiveMessage(message);

            return Task.FromResult(true);
        }

        public Task<bool> RemoveMessage(DateTime id)
        {
            var removed = Messages.RemoveAll(new Predicate<UserMessage>((msg) => msg.Id.Equals(id)));
            return Task.FromResult(removed > 0);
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
