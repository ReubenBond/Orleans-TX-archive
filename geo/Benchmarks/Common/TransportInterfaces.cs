using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GeoBenchmarks.Common
{
  
   
    public interface IRequest
    {

    }

    public interface ISimpleRequest : IRequest
    {
  

        Task<string> ProcessRequestOnServer();

        //Changed PorcessResponseOnClient to return string encoded "result" back to the conductor.
        Task<string> ProcessResponseOnClient(string response);
    }

    public interface ISocket
    {
        Task Send(string message);

        Task Close(string message);

    }

 
 
}
