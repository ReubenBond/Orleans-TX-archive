using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using HelloWorld.Interfaces;
using Orleans;
using Orleans.EventSourcing.Transactions;

namespace HelloWorld.Grains
{

    public class BankGrain : Grain, IBankGrain
    {
      

        public Task<bool> TryTransfer(Guid fromAccount, Guid toAccount, int ammount)
        {
            throw new NotImplementedException();
        }

       
    }

}
