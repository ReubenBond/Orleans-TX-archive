using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HelloWorld.Grains
{
    [Serializable]
    public class AccountState
    {
        public int Balance { get; set; } = 0;


        public void Apply(RelativeUpdateEvent updateEvent)
        {
            Balance += updateEvent.Change;
        }


        public void Apply(AbsoluteUpdateEvent updateEvent)
        {
            Balance = updateEvent.Value;
        }
    }

    [Serializable]
    public abstract class AccountEvent { }


    [Serializable]
    public class RelativeUpdateEvent : AccountEvent { public int Change { get; set; } }

    [Serializable]
    public class AbsoluteUpdateEvent : AccountEvent { public int Value { get; set; } }

}
