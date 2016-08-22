#if OnGeoBranch

using Orleans;
using Hello.Interfaces;
using System.Threading.Tasks;
using System.Collections.Generic;
using System;
using Orleans.Providers;
using Orleans.QueuedGrains;
using Orleans.LogViews;
using Orleans.Streams;
using Orleans.Runtime;

#pragma warning disable 1998

namespace Hello.Grains
{

 

    [Serializable]
    public class HelloGrainState   
    {
        public List<string> LastTenMessages { get; set; }

        public HelloGrainState()
        {
            LastTenMessages = new List<string>();
        }
    }

    [Serializable]
    public class Append : IUpdateOperation<HelloGrainState>
    {
        public string Message { get; set; }
        
        public void ApplyToState(HelloGrainState state)
        {
            state.LastTenMessages.Add(Message);

            if (state.LastTenMessages.Count > 10)
            {
                state.LastTenMessages.RemoveAt(0);
            }
        }

    }

    
    [LogViewProvider(ProviderName = "SharedGlobalStore")]
    public class ReplicatedHelloGrain : QueuedGrainWithApplicableDeltas<HelloGrainState>, IReplicatedHelloGrain
    {
        public Task Hello(string arg)
        {
            Log.Info("Hello " + arg);
            EnqueueUpdate(new Append() { Message = arg } );
            return TaskDone.Done;
        }

        public async Task<string[]> GetTopMessagesAsync(bool syncGlobal)
        {
            string[] rval;

            Log.Info("GetTopMessagesAsync(" + syncGlobal + ")");

            if (syncGlobal)
            {
                await SynchronizeNowAsync();
                rval = ConfirmedState.LastTenMessages.ToArray();
            }
            else
            {
                rval = TentativeState.LastTenMessages.ToArray();
            }

            subscribers.Notify((observer) => observer.OnChange());

            Log.Info("GetTopMessagesAsync(" + syncGlobal + ") -> " + rval);

            return rval;
        }

        private ObserverSubscriptionManager<IReplicatedHelloGrainObserver> subscribers;

        public async Task Subscribe(IReplicatedHelloGrainObserver observer)
        {
            Log.Info("Subscribe");
            subscribers.Subscribe(observer);
        }
        public async Task Unsubscribe(IReplicatedHelloGrainObserver observer)
        {
            Log.Info("Unsubscribe");
            subscribers.Unsubscribe(observer);
        }



        public override async Task OnActivateAsync()
        {
            subscribers = new ObserverSubscriptionManager<IReplicatedHelloGrainObserver>();
            Log = GetLogger();
            Log.Info("OnActivateAsync");
        }

        private Logger Log;


        protected override void OnConfirmedStateChanged()
        {
            Log.Info("OnConfirmedStateChanged");
            subscribers.Notify((observer) => observer.OnChange());
        }

        /*

        private IAsyncStream<String[]> _notificationstream;

        protected IAsyncStream<String[]> NotificationStream
        {
            get
            {
                if (_notificationstream == null)
                {
                    IStreamProvider streamProvider = base.GetStreamProvider("SimpleMessageStreamProvider");
                    _notificationstream = streamProvider.GetStream<String[]>(new Guid(), "topmessages-" + this.IdentityString);
                }
                return _notificationstream;
            }
        }

        public async Task<IViewStream<String[]>> GetTopMessagesStreamAsync()
        {
            // make sure to receive from now on
            ReceiveStateChangeNotifications(true);

            return new TopMessagesStream()
            {
                Grain = this,
                Stream = NotificationStream
            };
        }

        public override async Task OnStateChangeAsync(LocalVersion version)
        {
            var cur = (await GetLocalStateAsync()).LastTenMessages.ToArray();

            await NotificationStream.OnNextAsync(cur);
        }


        [Serializable]
        public class TopMessagesStream : IViewStream<String[]>
        {
            public IReplicatedHelloGrain Grain { get; set; }
            public IAsyncStream<String[]> Stream { get; set; }


            private bool started;

            public async Task<string[]> Latest()
            {
                if (!started)
                {
                    started = true;
                    return await Grain.GetTopMessagesAsync();
                }
            }

            public Task Unsubscribe()
            {
                throw new NotImplementedException();
            }
        }
         * */

    
    }


     
 
}

#endif