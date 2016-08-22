using GeoBenchmarks.Common;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
#pragma warning disable 1998

namespace Hello.Benchmarks
{
    public class Benchmark : IBenchmark
    {
        // name of this benchmark
        public string Name { get { return "hello"; } }

        // list of scenarios for this benchmark
        public IEnumerable<IScenario> Scenarios { get { return scenarios; } }

        private IScenario[] scenarios = new IScenario[] 
        {
            new RobotHello(1,1),
            new RobotHello(4,4),
            new RobotHello(100,1),
            new HttpHello(1,1),
            new HttpHello(4,10),
            new WebsocketHello(1,1),
            new WebsocketHello(4,10),
            new OrleansHello(1,1),
            new OrleansHello(4,10),
            new ReplicatedOrleansHello(1,1),
            new ReplicatedOrleansHello(4,10),
            new TCPHello(0),
            new TCPHello(100),
            new ReactiveOrleansHello(1, true, false),
            new ReactiveOrleansHello(2, true, false),
            new ReactiveOrleansHello(10, true, false),
            new ReactiveOrleansHello(100, true, false)
        };

        public IScenario CreateScenarioFromJson(JObject json, int seed)
        {
            // select scenario based on matching the name             
            return scenarios
              .Where(s => s.Name.Equals((string) json["select"], StringComparison.CurrentCultureIgnoreCase))
              .FirstOrDefault();
        }


        // parsing of http requests
        public IRequest ParseRequest(string verb, IEnumerable<string> urlpath, NameValueCollection arguments, string body)
        {
            if (verb == "GET" && string.Join("/", urlpath) == "hello")
            {
                if (arguments["command"] == "http")
                {
                    return new GetRequest(int.Parse(arguments["nr"]));
                }
                else if (arguments["command"] == "orleans")
                {
                    return new OrleansHelloRequest(int.Parse(arguments["nr"]));
                }
                else if (arguments["command"] == "replicatedorleans")
                {
                    return new ReplicatedOrleansHelloRequest(int.Parse(arguments["nr"]));
                }
                else if (arguments["command"] == "tcp")
                {
                    return new HelloTcpRequest(int.Parse(arguments["nr"]), int.Parse(arguments["reps"]));
                }
            }

            if (verb == "WS" && string.Join("/", urlpath) == "hello")
            {
                if (arguments["command"] == "reactive")
                {
                    return new ReactiveOrleansSocketRequest(int.Parse(arguments["numrobots"]), int.Parse(arguments["robotnr"]), bool.Parse(arguments["poll"]), int.Parse(arguments["grainnr"]));
                }
                else if (arguments["command"] == "ws")
                {
                    return new SocketRequest(int.Parse(arguments["numreqs"]));
                }
            }
           
            return null; // URL not recognized
        }

    }
}
