using Orleans;
using Hello.Interfaces;
using System.Threading.Tasks;
using System.Collections.Generic;
using System;
using Orleans.Runtime;
using Orleans.EventSourcing;
using Orleans.MultiCluster;
using Orleans.Providers;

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

        public void Apply(Append appendEvent)
        {
            LastTenMessages.Add(appendEvent.Message);

            if (LastTenMessages.Count > 10)
            {
                LastTenMessages.RemoveAt(0);
            }
        }
    }

    [Serializable]
    public class Append
    {
        public string Message { get; set; }
    }

    [OneInstancePerCluster]
    [LogConsistencyProvider(ProviderName="StateStorage")]
    [StorageProvider(ProviderName = "GlobalStore")]
    public class ReplicatedHelloGrain : JournaledGrain<HelloGrainState>, IMultipleHelloGrain
    {
        public Task Hello(string arg)
        {
            Log.Info("Hello " + arg);
            RaiseEvent(new Append() { Message = arg } );
            return Task.CompletedTask;
        }

        public async Task<string[]> GetTopMessagesAsync(bool syncGlobal)
        {
            string[] rval;

            Log.Info("GetTopMessagesAsync(" + syncGlobal + ")");

            if (syncGlobal)
            {
                await RefreshNow();
                rval = State.LastTenMessages.ToArray();
            }
            else
            {
                rval = TentativeState.LastTenMessages.ToArray();
            }

            subscribers.Notify((observer) => observer.OnChange());

            Log.Info("GetTopMessagesAsync(" + syncGlobal + ") -> " + rval);

            return rval;
        }

        private ObserverSubscriptionManager<IMultipleHelloGrainObserver> subscribers;

        public async Task Subscribe(IMultipleHelloGrainObserver observer)
        {
            Log.Info("Subscribe");
            subscribers.Subscribe(observer);
        }
        public async Task Unsubscribe(IMultipleHelloGrainObserver observer)
        {
            Log.Info("Unsubscribe");
            subscribers.Unsubscribe(observer);
        }



        public override async Task OnActivateAsync()
        {
            subscribers = new ObserverSubscriptionManager<IMultipleHelloGrainObserver>();
            Log = GetLogger();
            Log.Info("OnActivateAsync");
        }

        private Logger Log;


        protected override void OnStateChanged()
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
            public IMultipleHelloGrain Grain { get; set; }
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
