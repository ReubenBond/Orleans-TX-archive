using Orleans;
using Orleans.Concurrency;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Comp.Interfaces
{
    public interface IChirperUserGrain : IGrainWithStringKey
    {
        //Task<List<UserMessage>> GetMessages(DateTime from);
        //Task<Timeline> GetTimeline(DateTime from);

        Task<Timeline> GetTimeline();

        Task Follow(string userName, bool push);
        Task Unfollow(string userName, bool push);
        Task Post(DateTime timestamp, string text);
        Task<bool> Unpost(DateTime time);

        // for pushing clients: subscribe to messages
        Task SubscribeToMessages(IMessageObserver observer);
        Task UnsubscribeFromMessages(IMessageObserver observer);

#if OnReactiveBranch

        // for reactive observer clients: subscribe to timelines
        Task<Timeline> SubscribeToTimeline(ITimelineObserver observer, DateTime from);
        Task UnsubscribeFromTimeline(ITimelineObserver observer);

#endif

    }

    [Serializable]
    public class UserMessage
    {
        public DateTime Id { get; set; }
        public string Text { get; set; }
        public string Username { get; set; }
        public DateTime TimeStamp { get; set; }


        public UserMessage(DateTime id, string text, string userName)
        {
            this.Text = text;
            this.Username = userName;
            this.Id = id;
            this.TimeStamp = DateTime.UtcNow;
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
