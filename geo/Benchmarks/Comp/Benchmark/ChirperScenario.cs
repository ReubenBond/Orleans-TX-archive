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
    class ChirperScenario<Client> : LoadRampTemplate<ChirperScenario<Client>.State>
        where Client : IChirperClient, new()
    {
        public ChirperParameters parameters;

        // standard parameters for the fixed-rate template

        public override int StartLoad { get { return parameters.startload; } }

        // time to go from zero to max load
        public override TimeSpan RampDuration { get { return TimeSpan.FromSeconds(parameters.rampduration); } }

        // maximum load (= # of minirobots = # concurrent requests)
        public override int MaxLoad { get { return parameters.maxload; } }

        // time to stay at max load
        public override TimeSpan HoldDuration { get { return TimeSpan.FromSeconds(parameters.holdduration); } }

        // granularity of steps
        public override TimeSpan Resolution { get { return TimeSpan.FromMilliseconds(parameters.resolution); } }

        // how many steps to include for smoothing throughput result
        public override TimeSpan ThroughputWindow { get { return TimeSpan.FromSeconds(parameters.throughputwindow); } }



        public ChirperScenario(ChirperParameters parameters, int? seed = null)
        {
            this.parameters = parameters;
            parameters.InitRandomSeed();
        }

        public override string Name
        {
            get { return parameters.ToString(); }
        }

        public override BaseParameters BaseParameters => parameters;


        public class State
        {
            public IRobotContext context;
            public List<string> users;
            public Random random;
            public List<IChirperClient> clients;
        }


        public override Task<State> InitializeRobot(IRobotContext context)
        {
            return Task.FromResult(new State()
            {
                context = context,
                users = new List<string>(),
                random = new Random(context.RobotNumber ^ parameters.randomseed),
                clients = new List<IChirperClient>(parameters.maxload),
            });
        }

        public override void StartMiniRobot(IMiniRobotContext context)
        {
            var state = context.RobotState;

            // each minirobot operates a client
            var client = new Client();
            var userid = GetUserid(context.RobotState.context.RobotNumber, context.MiniRobotNumber);
            lock (state.clients)
            {
                if (!context.CancellationToken.IsCancellationRequested)
                {
                    client.Initialize(userid, state.users.ToArray(), state.random, parameters, MakeClientTracer(state.context, userid), context.CancellationToken, context);
                    state.clients.Add(client);
                }
            }
            // add all users from up to two steps back
            if (context.MiniRobotNumber > 2)
                lock (state.users)
                    for (int i = 0; i < NumRobots; i++)
                        state.users.Add(GetUserid(i, context.MiniRobotNumber));
        }

        public override Task CleanupRobot(State state)
        {
            // wait for all clients to be shut down
            state.context.Trace($"RobotWait for {state.clients.Count} clients");

            return Task.WhenAll(state.clients.Select(mr => mr.Task)).WithTimeout(TimeSpan.FromMinutes(3), "stop minirobots");
        }

        private string GetUserid(int number, int nr)
        {
            return parameters.randomseed.ToString() + "R" + number.ToString() + "#" + nr;
        }

        private static Action<string> MakeClientTracer(IRobotContext context, string userid)
        {
            return (s) => context.Trace($" client{userid}: {s}");
        }

    }
}