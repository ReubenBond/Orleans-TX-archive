using System;
using GeoBenchmarks.Common;
using Newtonsoft.Json.Linq;
using System.Collections.Generic;
using System.Linq;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using Microsoft.WindowsAzure.Storage;
using Microsoft.WindowsAzure.Storage.Auth;
using Microsoft.WindowsAzure.Storage.Table;
using Conductor.Webrole;
using Newtonsoft.Json;
using System.Diagnostics;


namespace Conductor.Webrole
{
    public class Conductor : IConductorContext
    {

        public static Conductor Instance { get { return _instance ?? (_instance = new Conductor()); } }

        private static Conductor _instance;

        private Conductor() { }


        public GeoBenchmarks.Console console;

        public CancellationTokenSource canceller;

        private string testname;
        private string scenarioname;
        private int scenarioindex;

        private StringBuilder consolelog = new StringBuilder();

        public Dictionary<string, LoadGeneratorInfo> LoadGenerators = new Dictionary<string, LoadGeneratorInfo>();

        public string[] datacenters;

        IBenchmark benchmark;
        IReadOnlyList<GeoBenchmarks.Console.ScenarioInfo> scenarios;
        public List<RobotInfo> robots;

        private string CONDUCTORLOGNAME = "conductorlog";

        public class LoadGeneratorInfo
        {
            public string instance;
            public WebSocket ws;
            public string datacenter;
            public string lgname;
            public BatchWorker sendworker;
            public List<string> sendbuffer = new List<string>();
        }

        public class RobotInfo
        {
            public LoadGeneratorInfo loadgenerator;
            public TaskCompletionSource<string> promise;
            public Dictionary<string, LatencyDistribution> stats;
        }


        public CommandHub Hub;

        public void Broadcast(string a, string b)
        {
            if (!string.IsNullOrEmpty(a))
                System.Diagnostics.Trace.TraceInformation("{0} {1}", a, b);
            else
                System.Diagnostics.Trace.TraceInformation(b);

            if (!string.IsNullOrEmpty(scenarioname))
            {
                var formattedtime = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss.fff");
                consolelog.Append(formattedtime);
                consolelog.Append(' ');
                if (!string.IsNullOrEmpty(a))
                {
                    consolelog.Append(a);
                    consolelog.Append(" ");
                }
                consolelog.AppendLine(b);
            }


            if (Hub != null)
                try
                {
                    Hub.Clients.All.addNewMessageToPage(a, b);
                }
                catch (Exception)
                {
                }
        }




        private void SendToLoadGenerator(LoadGeneratorInfo lg, string message)
        {
            lock (lg.sendworker)
            {
                lg.sendbuffer.Add(message);
                lg.sendworker.Notify();
            }
        }

        private async Task SendWork(LoadGeneratorInfo lg)
        {
            var msgs = lg.sendbuffer;
            lg.sendbuffer = new List<string>();
            foreach (var message in msgs)
            {
                //consolelog.AppendLine(string.Format("SendAsync {0} ws{1} Start", lg.lgname, lg.ws.GetHashCode()));
                try
                {
                    var buffer = new ArraySegment<byte>(Encoding.UTF8.GetBytes(message.ToString()));
                    await lg.ws.SendAsync(buffer, WebSocketMessageType.Text, true, CancellationToken.None);
                    //consolelog.AppendLine(string.Format("SendAsync {0} ws{1} Done", lg.lgname, lg.ws.GetHashCode()));
                }
                catch (Exception e)
                {
                    consolelog.AppendLine(string.Format("SendAsync {0} ws{1} Failed {2}", lg.lgname, lg.ws.GetHashCode(), e));
                    throw e;
                }
            }
        }
       
        private void Run()
        {
            console = new GeoBenchmarks.Console(WriteLine, ReadLine);

            console.Welcome();

            canceller = new CancellationTokenSource();

            while (! canceller.IsCancellationRequested)
            {
                var testspec = console.SelectScenario();

                if (testspec == null)
                    break;

                polite_cancellation = false; // reset this if it was set in a prior test

                this.testname = testspec.testname;
                this.benchmark = testspec.benchmark;
                this.scenarios = testspec.scenarios;

                lock (LoadGenerators)
                {
                    if (LoadGenerators.Count == 0)
                    {
                        Broadcast("Failed", "cannot run scenario: no load generators");
                        continue;
                    }
                    foreach (var lg in LoadGenerators)
                    {
                        bool ws_is_ok = false;
                        try
                        {
                            ws_is_ok = lg.Value.ws.State == WebSocketState.Open;
                        }
                        catch { }
                        if (!ws_is_ok)
                        {
                            Broadcast("Failed", "cannot run scenario: load generator " + lg.Key + " is disconnected");
                            continue;
                        }
                    }
                }

                var testdirectory = TestResultStorage.GetOrCreateTestDirectory(testname).Result;
                var resultfiledirectory = TestResultStorage.GetOrCreateResultFileDirectory(testname).Result;

                CloudTableClient tableClient = Config.GetConductorStorage().CreateCloudTableClient();

                //var resultstable = new ResultsTable();

                Broadcast("Start Test", this.testname);
                var teststopwatch = new Stopwatch();
                teststopwatch.Start();

                int scenariocount = 0;
                foreach (var sinfo in scenarios)
                {
                    if (polite_cancellation)
                        break;

                    this.scenarioindex = scenariocount++;

                    if (this.scenarioindex < testspec.skip)
                        continue;

                    this.scenarioname = string.Format("{0:D3}-{1}", scenarioindex, sinfo.scenario.Name);
                    var scenariodirectory = testdirectory.GetDirectoryReference(scenarioname);

                    try
                    {
                        // construct a safe blob container n

                        this.robots = new List<RobotInfo>();

                        lock (LoadGenerators)
                        {
                            // sort load generators into data centers
                            var lgs = new Dictionary<string, List<LoadGeneratorInfo>>();
                            foreach (var lg in LoadGenerators.Values)
                            {
                                List<LoadGeneratorInfo> list;
                                if (!lgs.TryGetValue(lg.datacenter, out list))
                                    lgs[lg.datacenter] = list = new List<LoadGeneratorInfo>();
                                var pos = lg.datacenter.IndexOfAny(":./-".ToCharArray());
                                var dcname = (pos == -1) ? lg.datacenter : lg.datacenter.Substring(0, pos);
                                lg.lgname = string.Format("{0}-{1:D3}", dcname, list.Count());
                                list.Add(lg);                                

                                // send start msg for scenario
                                JObject message = JObject.FromObject(new
                                {
                                    type = "SCENARIO",
                                    testname = testname,
                                    lgname = lg.lgname,
                                    benchmarkname = benchmark.Name,
                                    scenarioname = scenarioname,
                                    scenarioparameters = sinfo.scenario.JsonParameters
                                });

                                SendToLoadGenerator(lg, message.ToString());
                            }
                            
                            //determine datacenters to be used
                            if (testspec.datacenters != null)
                            {
                                datacenters = testspec.datacenters.ToArray();
                                for (int i = 0; i <  datacenters.Length; i++)  
                                if (! lgs.ContainsKey(datacenters[i]))
                                   throw new Exception("specified datacenter not present");

                                var dcs = sinfo.spec["selectdcs"];
                                if (dcs != null && dcs.HasValues)
                                    datacenters = dcs.Children().Select(i => datacenters[int.Parse(i.ToString())]).ToArray();

                            }
                            else
                                datacenters = lgs.Keys.ToArray();

                            // determine number of load generators per data center to use
                            int? lgsperdc = null;
                            if (sinfo.spec != null)
                            {
                                JToken lgsperdc_spec;
                                if (sinfo.spec.TryGetValue("lgsperdc", out lgsperdc_spec))
                                    lgsperdc = int.Parse(lgsperdc_spec.ToString());
                            }

                            Func<int, int> num_lgs_to_use = (int listsize) =>
                             {
                                 if (! lgsperdc.HasValue)
                                     return listsize;
                                 if (listsize < lgsperdc.Value)
                                     throw new Exception("not enough load generators to satisfy lgsperdc spec");
                                 return lgsperdc.Value;
                             };

                            // assign robots to load generators using nested round-robin
                            for (int i = 0; i < sinfo.scenario.NumRobots; i++)
                            {
                                var list = lgs[datacenters[i % datacenters.Length]];
                                var lg = list[(i / datacenters.Length) % num_lgs_to_use(list.Count())];
                                robots.Add(new RobotInfo() { loadgenerator = lg });
                            }

                            Task.WaitAll(lgs.SelectMany(kvp => kvp.Value).Select(lg => lg.sendworker.WaitForCurrentWorkToBeServiced()).ToArray(), canceller.Token);
                        }


                        if (canceller.IsCancellationRequested)
                            throw new Exception("Canceled");

                        var scenariotask = RunScenario(sinfo.scenario, canceller.Token);

                   
                        scenariotask.Wait(canceller.Token);

                        if (canceller.IsCancellationRequested)
                            throw new Exception("Canceled");

                        var result = scenariotask.Result;

                        // collect stats from all robots
                        var overallstats = new Dictionary<string, LatencyDistribution>();
                        foreach (var robot in robots)
                            if (robot.stats != null)
                                foreach (var kkvp in robot.stats)
                                {
                                    if (!overallstats.ContainsKey(kkvp.Key))
                                        overallstats.Add(kkvp.Key, new LatencyDistribution());
                                    overallstats[kkvp.Key].MergeDistribution(kkvp.Value);
                                }

                        Broadcast(
                            string.Format("Result ({0}/{1})", scenarioindex+1, scenarios.Count),
                            result + " " + GeoBenchmarks.Common.Util.PrintStats(overallstats)
                        );

                        if (result.StartsWith("{"))
                        {
                            // save json
                            var json = JsonConvert.DeserializeObject<JObject>(result);
                            json.Add("benchmark", benchmark.Name);
                            json.Add("testname", testname);
                            json.Add("scenarioname", scenarioname);
                            json.Add("scenarioindex", scenarioindex);
                            var id = (testname + scenarioname).GetHashCode().ToString("X");
                            json.Add("id", id);
                            json.Add("datacenters", new JArray(datacenters));
                            AddFieldsIfNotExist(json, sinfo.spec);                                 
                            var filename = string.Format("result-{0}.json", id);
                            { // save in tests directory
                                var resultblob = scenariodirectory.GetBlockBlobReference(filename);
                                resultblob.Properties.ContentType = "application/json";
                                resultblob.UploadText(json.ToString());
                            }
                            { // save in resultfile directory
                                var resultblob = resultfiledirectory.GetBlockBlobReference(filename);
                                resultblob.Properties.ContentType = "application/json";
                                resultblob.UploadText(json.ToString());
                            }
                        }

                        LatencyDistribution stats = null;
                        if (overallstats.Any())
                        {
                            stats = overallstats.First().Value;
                        }

                        //resultstable.RecordResult(testname, scenarioname, result, stats);

                        if (overallstats.Count > 0)
                            System.Console.WriteLine("Stats", GeoBenchmarks.Common.Util.PrintStats(overallstats));

                    }
                    catch (Exception e)
                    {
                        Broadcast("Error", "Caught Exception during scenario " + scenarioname + ":" + e);
                    }

                    var blob = scenariodirectory.GetBlockBlobReference(CONDUCTORLOGNAME);
                    scenarioname = "";
                    robots = null;
                    blob.UploadText(consolelog.ToString());
                    consolelog.Clear();
                }

                teststopwatch.Stop();
                Broadcast("End Test", string.Format("{0} elapsed:{1}", this.testname, teststopwatch.Elapsed));
            }

            IEnumerable<WebSocket> connected;
            lock (LoadGenerators)
                connected = LoadGenerators.Values.Select(lgi => lgi.ws).ToList();

            LoadGenerators.Clear();

            foreach (var ws in connected)
                try
                {
                    ws.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "Console Shutting Down", CancellationToken.None);
                }
                catch (Exception )
                {
                }

            Broadcast("Console Terminated", "(reload page to start new one)");

            console = null;

        }
        public int NumRobots
        {
            get;
            set;
        }

        private void AddFieldsIfNotExist(JObject target, JObject source)
        {
            if (source == null)
                return;
            var keys = target.Children().Select(t => ((JProperty)t).Name).ToList();
            foreach (var t in source)
                if (!keys.Contains(t.Key))
                    target.Add(t.Key, source[t.Key]);
        }


        public async Task<string> RunRobot(int robotnumber, string parameters = "")
        {
            var robot = robots[robotnumber];

            Util.Assert(robot.promise == null, "promise not null");
            robot.promise = new TaskCompletionSource<string>();

            //var message = "START " + testname + " " + robotnumber + " " + parameters;
            JObject message = JObject.FromObject(new
            {
                type = "START",
                robotnr = robotnumber,
                args = parameters
            });

            SendToLoadGenerator(robot.loadgenerator, message.ToString());

            return await robot.promise.Task;
        }

        public void StopRobots()
        {
            JObject message = JObject.FromObject(new
            {
                type = "STOP"
            });
            foreach (var lg in LoadGenerators)
            {
                SendToLoadGenerator(lg.Value, message.ToString());
            }
        }

        public void OnRobotMessage(int robotnumber, string message, Dictionary<string, LatencyDistribution> stats)
        {
            var robot = robots[robotnumber];
            var promise = robot.promise;
            robot.promise = null;
            robot.stats = stats;

           // for debugging, simulate a failure
           // if (!hit && robotnumber == 40)
           // {
           //     hit = true;
           //     robot.loadgenerator.ws.Abort(); // simulate failure
           // }

            promise.SetResult(message);
        }

      //  private static bool hit;

        public void OnDisconnect(string instance, string message)
        {
            //  lock (LoadGenerators)
            // {
            //             if (LoadGenerators.Remove(instance))
            //          {
            Broadcast("Disconnected", instance + ": " + message);
            //if (robots != null)
            //    foreach (RobotInfo r in robots)
            //        if (r.loadgenerator.instance == instance && r.promise != null)
            //            r.promise.TrySetResult("ERROR: Lost Connection");
            //  }
            // }
        }

        public void OnConnect(string instance, string datacenter, WebSocket ws)
        {
            LoadGeneratorInfo current;

            lock (LoadGenerators)
            {
                if (LoadGenerators.TryGetValue(instance, out current))
                {
                    Broadcast("Reconnected", instance);
                    try
                    {
                        System.Diagnostics.Trace.TraceInformation("{0} Abort because superseded by {1}", current.ws, ws);
                        current.ws.Abort();
                    }
                    catch
                    {
                    }
                    current.ws = ws;
                }
                else {
                    var lg = LoadGenerators[instance] = new LoadGeneratorInfo()
                    {
                        instance = instance,
                        datacenter = datacenter,
                        ws = ws,
                    };
                    lg.sendworker = new BatchWorkerFromDelegate(() => SendWork(lg));

                    ShowGenerators();
                }
            }

            if (robots != null)
            {
                var danglingrobots = new List<string>();
                for (int i = 0; i < robots.Count(); i++)
                    if (robots[i].loadgenerator.instance == instance
                        && robots[i].promise != null
                        && !robots[i].promise.Task.IsCompleted)
                        danglingrobots.Add(i.ToString());
                JObject message = JObject.FromObject(new
                {
                    type = "RESUME",
                    testname = testname,
                    scenarioname = scenarioname,
                    robotnrs = string.Join(",", danglingrobots)
                });
                System.Diagnostics.Trace.TraceInformation("{0} Sending {1}", ws, message);

                SendToLoadGenerator(LoadGenerators[instance], message.ToString());
            }


         
        }

        public void ShowGenerators()
        {
            lock (LoadGenerators)
            {
                if (LoadGenerators.Count == 0)
                    Broadcast("Connected Generators", "None");
                else
                    Broadcast("Connected Generators (" + LoadGenerators.Count.ToString() + ")", string.Join(" ", LoadGenerators.Keys));
            }
        }

        private async Task<string> RunScenario(IScenario scenario, CancellationToken token)
        {
            try
            {
                Broadcast("Start Scenario", benchmark.Name + "." + scenario.Name);

                return await scenario.ConductorScript(this, token);
            }
            catch (Exception e)
            {
                return "ERROR: exception " + e.ToString();
            }
            finally
            {
                Broadcast("End Scenario", benchmark.Name + "." + scenario.Name);
            }
        }

        public void WriteLine(string what)
        {
            Broadcast("", what);
        }

        public string ReadLine()
        {
            string command = null;

            lock (commands)
            {
                if (commands.Count > 0)
                    command = commands.Dequeue();
            }

            if (command == null)
            {
                //Broadcast("#>>>>", "Please enter a command");

                lock (commands)
                {
                    while (commands.Count == 0)
                        System.Threading.Monitor.Wait(commands);

                    command = commands.Dequeue();
                }
            }

            Broadcast("Entered", command);

            return command;
        }

        private Queue<string> commands = new Queue<string>();
        private bool polite_cancellation;

        public void Typed(string command)
        {

            if (console == null)
            {
                Thread thread = new Thread(new ThreadStart(Run));
                thread.Start();

                return;
            }

            if (!string.IsNullOrEmpty(command))
            {
                if (command == "kill")
                {
                    if (canceller != null)
                        canceller.Cancel();
                }
                else if (command == "cancel")
                {
                    polite_cancellation = true;
                }
                else
                {
                    // queue the command
                    lock (commands)
                    {
                        commands.Enqueue(command);
                        if (commands.Count == 1)
                            System.Threading.Monitor.PulseAll(commands);
                    }
                }
            }
        }

        public void Trace(string info)
        {
            Broadcast("", info);
        }


        public string[] DataCenters
        {
            get { return datacenters; }
        }
    }
}