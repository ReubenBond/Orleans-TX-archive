using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GeoBenchmarks.Common;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json;
using System.Collections.Concurrent;
using Orleans;
using Comp.Interfaces;
using System.Diagnostics;
using System.Threading;
using Newtonsoft.Json.Converters;
using Comp.Benchmarks;
using GeoBenchmarks.Common.Templates;

namespace Comp.Benchmarks
{
    class ChirperScenario<Client> : LoadRampTemplate, IScenarioWithDescriptiveName
        where Client : IChirperClient, new()
    {
        public ChirperParameters parameters;
        private TestConfiguration configuration;

        // standard parameters for the fixed-rate template

        public override int StartLoad { get { return parameters.startload; } }

        // time to go from zero to max load
        public override TimeSpan RampDuration { get { return TimeSpan.FromSeconds(parameters.rampduration); } }

        // maximum load (= # of minirobots = # concurrent requests)
        public override int MaxLoad { get { return parameters.maxload; } }

        // time to stay at max load
        public override TimeSpan HoldDuration { get { return TimeSpan.FromSeconds(parameters.holdduration); } }

        // granularity of steps
        public override int Resolution { get { return parameters.resolution; } }

        // how many steps to include for smoothing throughput result
        public override TimeSpan ThroughputWindow { get { return TimeSpan.FromSeconds(parameters.throughputwindow); } }

 

        public ChirperScenario(ChirperParameters parameters, TestConfiguration configuration, TestCoordinates coordinates)
        {
            this.parameters = parameters;
            this.configuration = configuration;
            parameters.InitRandomSeed(coordinates);
        }

        public string Name
        {
            get { return parameters.ToString(); }
        }

        public override TestConfiguration Configuration => configuration;

        public override IEnumerable<string> RateMetrics => Enum.GetNames(typeof(RateCategories));


        public class Robot : IRobot
        {
            public int numRobots;
            public IRobotContext robotContext;
            public List<string> users;
            public Random random;
            public List<IChirperClient> clients;
            public ChirperParameters parameters;

            private string GetUserid(int number, int nr)
            {
                return parameters.randomseed.ToString() + "R" + number.ToString() + "#" + nr;
            }

            public Task StartNewRequestLoop(IRequestLoopContext context)
            {
                // each minirobot operates a client
                var client = new Client();
                var userid = GetUserid(robotContext.RobotNumber, context.RequestLoopNumber);
                lock (clients)
                {
                    if (!context.CancellationToken.IsCancellationRequested)
                    {
                        client.Initialize(userid, users.ToArray(), random, parameters, MakeClientTracer(robotContext, userid), context.CancellationToken, context);
                        clients.Add(client);
                    }
                }
                // add all users from up to two steps back
                if (context.RequestLoopNumber > 2)
                    lock (users)
                        for (int i = 0; i < numRobots; i++)
                            users.Add(GetUserid(i, context.RequestLoopNumber));

                return client.Task;
            }

            public Task Cleanup()
            {
                robotContext.Trace($"RobotWait for {clients.Count} clients");

                return Task.WhenAll(clients.Select(mr => mr.Task)).WithTimeout(TimeSpan.FromMinutes(3), "stop minirobots");
            }

        }


        public override Task<IRobot> InitializeRobot(IRobotContext context)
        {
            return Task.FromResult((IRobot) new Robot()
            {
                numRobots = NumRobots,
                robotContext = context,
                users = new List<string>(),
                random = new Random(context.RobotNumber ^ parameters.randomseed),
                clients = new List<IChirperClient>(parameters.maxload),
                parameters = parameters
            });
        }

    
       

        private static Action<string> MakeClientTracer(IRobotContext context, string userid)
        {
            return (s) => context.Trace($" client{userid}: {s}");
        }

    }
}