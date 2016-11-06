using Comp.Benchmarks;
using Orleans;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Comp.Interfaces
{
    public interface IChirperClient
    {
        Task Initialize(string username, string[] users, Random random, ChirperParameters parameters);
        Task Start();
        void Stop();

        int GetActionStarted();
        int GetActionFinished();
        int GetActionFailed();
    }

    public interface IMessageObserver : IGrainObserver
    {
        void ReceiveMessage(UserMessage msg);
    }

    public interface IMessageChunkGrain : Orleans.IGrainWithStringKey
    {
        Task<List<UserMessage>> getMessages();

        Task<bool> AddMessage(UserMessage message);
        Task<bool> RemoveMessage(Guid id);
    }

    public interface IChirperUserGrain : IGrainWithStringKey
    {
        Task<List<string>> GetFollowersList();
        Task<List<UserMessage>> GetMessages(int amount);
        Task<Timeline> GetTimeline(int amount);

        Task Follow(string userName);
        Task Unfollow(string userName);
        Task<Guid> PostText(string text);
        Task<bool> DeleteText(Guid guid);

        Task SubscribeToMessages(IMessageObserver observer);
        Task UnsubscribeFromMessages(IMessageObserver observer);
    }

    [Serializable]
    public class UserMessage
    {
        public Guid MessageId { get; set; }
        public string Text { get; set; }
        public DateTime Timestamp { get; set; }
        public string Username { get; set; }


        public UserMessage(string text, string userName)
        {
            this.MessageId = Guid.NewGuid();
            this.Text = text;
            this.Username = userName;
            this.Timestamp = DateTime.Now;
        }

        public override string ToString()
        {
            StringBuilder str = new StringBuilder();
            str.Append("Message: '").Append(Text).Append("'");
            str.Append(" from @").Append(Username);
            return str.ToString();
        }
    }

    [Serializable]
    public class Timeline
    {
        public List<UserMessage> Posts { get; set; }
        public Timeline(List<UserMessage> posts)
        {
            Posts = posts;
        }
    }
}
