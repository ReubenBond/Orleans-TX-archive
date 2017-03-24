using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Comp.Interfaces;
using Orleans;

namespace Comp.Grains
{
    /*

    //[StorageProvider(ProviderName = "MemoryStore")]
    class MessageChunkGrain : Grain, IMessageChunkGrain
    {
        public static double MessageChunkSize = 10;
        List<UserMessage> Msgs;



        public Task<List<UserMessage>> getMessages()
        {
            return Task.FromResult(Msgs);
        }


        /// <summary>
        /// Add a message to the MessageList.
        /// </summary>
        /// <param name="message"></param>
        /// <returns>
        /// False if the message could not be added because the list was full,
        /// True otherwise.
        /// </returns>
        public Task<bool> AddMessage(UserMessage message)
        {
            if (Msgs.Count > MessageChunkSize)
            {
                return Task.FromResult(false);
            }
            Msgs.Add(message);
            //await WriteStateAsync();
            return Task.FromResult(true);
        }

        public async Task<bool> RemoveMessage(Guid messageId)
        {
            var removed = Msgs.RemoveAll(new Predicate<UserMessage>((msg) => msg.Id.Equals(messageId)));
            if (removed > 0)
            {
                return true;
            }
            return false;
        }



        public override Task OnActivateAsync()
        {
            if (Msgs == null)
            {
                Msgs = new List<UserMessage>();
            }
            return TaskDone.Done;
        }
    }
    */
}
