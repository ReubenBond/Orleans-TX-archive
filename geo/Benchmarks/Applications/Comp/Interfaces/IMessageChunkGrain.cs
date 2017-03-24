using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Comp.Interfaces
{
    public interface IMessageChunkGrain : Orleans.IGrainWithStringKey
    {
        Task<List<UserMessage>> getMessages();

        Task<bool> AddMessage(UserMessage message);
        Task<bool> RemoveMessage(Guid id);
    }
}
