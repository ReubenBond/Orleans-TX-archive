using Orleans.Concurrency;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GeoBenchmarks.Operations.Implementation
{
    [Serializable]
    public class QueueState
    {
        public Queue<EnqueueEvent> Queue { get; set; } = new Queue<EnqueueEvent>();

        public int NextIn { get; set; }

        public int? NextOut
        {
            get
            {
                var count = Queue.Count;
                if (count == 0)
                {
                    return null;
                }
                else
                {
                    return NextIn - count;
                }
            }
        }

        public EnqueueResponse Apply(EnqueueEvent evt)
        {
            Queue.Enqueue(evt);

            return new EnqueueResponse()
            {
                Position = NextIn++,
                IsFirst = Queue.Count == 1
            };
        }

        public struct EnqueueResponse
        {
            public int Position;
            public bool IsFirst;
        }


        public DequeueResponse Apply(DequeueEvent deq)
        {
            return new DequeueResponse()
            {
                Position = NextIn - Queue.Count,
                Dequeued = Queue.Dequeue(),
                IsLast = Queue.Count == 0
            };
        }

        public struct DequeueResponse
        {
            public EnqueueEvent Dequeued;
            public int Position;
            public bool IsLast;
        }


        public interface IEvent { }

        [Serializable, Immutable]
        public class EnqueueEvent : IEvent
        {
            public IOperation Operation { get; set; }

            public Settings Settings { get; set; }
        }

        [Serializable, Immutable]
        public class DequeueEvent : IEvent
        {
            public static readonly DequeueEvent Instance = new DequeueEvent();
        }

 
    }
}
