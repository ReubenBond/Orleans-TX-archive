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
using Orleans;

namespace Conductor.Webrole
{
    public class Conductor : IConductorContext
    {

        public static Conductor Instance { get { return _instance ?? (_instance = new Conductor()); } }

        private static Conductor _instance;

        private Conductor() { }


        public GeoBenchmarks.Common.Console console;

        public CancellationTokenSource canceller;

        private string testname;
        private string scenarioname;
        private int scenarioindex;

        private ScenarioInfo currentScenario;
        public TestConfiguration Configuration => currentScenario.configuration;
        public TestCoordinates Coordinates => currentScenario.coordinates;


        private StringBuilder consolelog = new StringBuilder();

        public Dictionary<string, LoadGeneratorInfo> LoadGenerators = new Dictionary<string, LoadGeneratorInfo>();

        public string[] datacenters;
        int frontends;

        IBenchmark benchmark;
        IReadOnlyList<ScenarioInfo> scenarios;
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
            console = new GeoBenchmarks.Common.Console(WriteLine, ReadLine);

            console.Welcome();

            canceller = new CancellationTokenSource();

            while (!canceller.IsCancellationRequested)
            {
                var testspec = console.SelectScenario();

                if (testspec == null)
                    break;

                polite_cancellation = false; // reset this if it was set in a prior test

                this.testname = testspec.testname;
                this.benchmark = testspec.benchmark;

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

                this.scenarios = ParseScenarios(testspec.spec).ToList();


                var testdirectory = TestResultStorage.GetOrCreateTestDirectory(testname).Result;
                var resultfiledirectory = TestResultStorage.GetOrCreateResultFileDirectory(testname).Result;

                if (benchmark is ISupportsPowerQuery queryfactory)
                {
                    var query = TestResultStorage.GetPowerQueryForResults(testname);
                    queryfactory.GeneratePowerQuery(query);
                    var queryblob = resultfiledirectory.GetBlockBlobReference("powerquery.m");
                    queryblob.Properties.ContentType = "text/plain";
                    queryblob.UploadText(query.ToString());
                }

                int successcount = 0;

                Broadcast("Start Test", this.testname);
                var teststopwatch = new Stopwatch();
                teststopwatch.Start();

                int fileswritten = 0;

                foreach (var sinfo in scenarios)
                {
                    if (polite_cancellation)
                        break;

                    currentScenario = sinfo;

                    this.scenarioindex = sinfo.coordinates.scenarioindex;

                    this.scenarioname = sinfo.coordinates.scenarioname;

                    var scenariodirectory = testdirectory.GetDirectoryReference(scenarioname);


                    try
                    {
                        this.robots = new List<RobotInfo>();
                        Dictionary<string, List<LoadGeneratorInfo>> lgs;

                        lock (LoadGenerators)
                        {
                            // sort load generators into data centers
                            lgs = new Dictionary<string, List<LoadGeneratorInfo>>();
                            foreach (var lg in LoadGenerators.Values)
                            {
                                // retrieve the list of load generators for the same data center
                                List<LoadGeneratorInfo> list;
                                if (!lgs.TryGetValue(lg.datacenter, out list))
                                    lgs[lg.datacenter] = list = new List<LoadGeneratorInfo>();

                                // determine the (short) name of the datacenter this load generator is on
                                var pos = lg.datacenter.IndexOfAny(":./-".ToCharArray());
                                var dcname = (pos == -1) ? lg.datacenter : lg.datacenter.Substring(0, pos);

                                // name this load generator using data center and sequence number
                                lg.lgname = string.Format("{0}-{1:D3}", dcname, list.Count());
                                list.Add(lg);

                                // send start msg for scenario
                                JObject message = JObject.FromObject(new
                                {
                                    type = "SCENARIO",
                                    lgname = lg.lgname,
                                    benchmark = JsonConvert.SerializeObject(testspec.spec.benchmark),
                                    coordinates = JsonConvert.SerializeObject(sinfo.coordinates),
                                    configuration = JsonConvert.SerializeObject(sinfo.configuration),
                                    parameters = sinfo.parameters.ToString(),
                                });

                                SendToLoadGenerator(lg, message.ToString());
                            }

                            // determine datacenters to be used
                            datacenters = sinfo.configuration.datacenters.Select(t => t.ToString()).ToArray();

                                for (int i = 0; i < datacenters.Length; i++)
                                    if (!lgs.ContainsKey(datacenters[i]))
                                        throw new Exception("specified datacenter not present");


                            // determine number of load generators per data center to use
                            frontends = sinfo.configuration.frontends;

                            // assign robots to load generators using nested round-robin
                            for (int i = 0; i < sinfo.scenario.NumRobots; i++)
                            {
                                var dcname = datacenters[i % datacenters.Length];
                                var list = lgs[dcname];
                                if (list.Count < frontends)
                                    throw new Exception("not enough front ends in datacenter " + dcname);
                                var lg = list[(i / datacenters.Length) % frontends];
                                robots.Add(new RobotInfo() { loadgenerator = lg });
                            }

                            Task.WaitAll(lgs.SelectMany(kvp => kvp.Value).Select(lg => lg.sendworker.WaitForCurrentWorkToBeServiced()).ToArray(), canceller.Token);
                        }

                        if (canceller.IsCancellationRequested)
                            throw new Exception("Canceled");

                        var scenariotask = RunScenario(sinfo, canceller.Token);


                        scenariotask.Wait(canceller.Token);

                        if (canceller.IsCancellationRequested)
                            throw new Exception("Canceled");


                        var endmsg = JObject.FromObject(new { type = "END" }).ToString();
                        foreach (var lg in LoadGenerators.Values)
                            SendToLoadGenerator(lg, endmsg);
 
                                var result = scenariotask.Result;
                        JObject measurements = null;
                        string result_displayed = null;

                        try
                        {
                            measurements = JsonConvert.DeserializeObject<JObject>(result);
                        }
                        catch (Exception)
                        {
                        }

                        string errormsg = null;

                        if (measurements == null)
                        {
                            // just display the result string in the console.
                            result_displayed = result ?? "null";
                        }
                        else
                        {
                            // display the result
                            result_displayed = JsonConvert.SerializeObject(measurements, Formatting.Indented);
                            if (result_displayed.Length > 20000)
                            {
                                result_displayed = $"(Large Result, {result_displayed.Length} characters)";
                            }

                            // and then save it in a Azure blob, along with all relevant information
                            var report = new TestSummary()
                            {
                                configuration = sinfo.configuration,
                                coordinates = sinfo.coordinates,
                                results = measurements,
                                parameters = sinfo.parameters,
                                benchmark = testspec.spec.benchmark,
                                runtimeConfiguration = RuntimeConfiguration.Instance
                            };
                            var jsonReport = JsonConvert.SerializeObject(report, Formatting.Indented);
                            var blobname = string.Format("result-{0}.json", sinfo.coordinates.id);
                            { 
                                // save in tests directory
                                var resultblob = scenariodirectory.GetBlockBlobReference(blobname);
                                resultblob.Properties.ContentType = "application/json";
                                resultblob.UploadText(jsonReport);
                            }
                            { 
                                // save in resultfile directory
                                var resultblob = resultfiledirectory.GetBlockBlobReference(blobname);
                                resultblob.Properties.ContentType = "application/json";
                                resultblob.UploadText(jsonReport);
                            }

                            if (measurements.TryGetValue("error", out var msg))
                                errormsg = (string) msg;
                            
                            fileswritten++;
                        }

                        if (!string.IsNullOrEmpty(errormsg))
                        {
                            Broadcast(
                               string.Format("Failed ({0}/{1})", scenarioindex + 1, scenarios.Count),
                               errormsg
                           );
                        }
                        else
                        {
                            successcount++;

                            Broadcast(
                                string.Format("Finished ({0}/{1})", scenarioindex + 1, scenarios.Count),
                                result_displayed
                            );
                        }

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
                Broadcast("End Test", string.Format($"{this.testname} ({successcount}/{scenarios.Count} succeeded, {fileswritten} recorded) elapsed: {teststopwatch.Elapsed}"));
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
                catch (Exception)
                {
                }

            Broadcast("Console Terminated", "(reload page to start new one)");

            console = null;

        }

        private class ScenarioInfo
        {
            public IScenario scenario;
            public TestCoordinates coordinates;
            public TestConfiguration configuration;
            public JObject parameters;
        }

        private IEnumerable<ScenarioInfo> ParseScenarios(TestSpecification tests)
        {
            // first, check available resources to use as defaults
            string[] datacenters;
            int frontends;

            lock (LoadGenerators)
            {
                var lgs = LoadGenerators.GroupBy(kvp => kvp.Value.datacenter);
                datacenters = lgs.Select(g => g.Key).OrderBy(n => n).ToArray();
                frontends = lgs.Select(grouping => grouping.Count()).Min();
            }

            int count = 0;

            for(int i = 0; i < tests.scenarios.Count(); i++)
            {
                var sc = tests.scenarios[i];

                var jsonParameters = sc.ToString();

                var coordinates = new TestCoordinates() {
                    benchmark = this.benchmark.Name,
                    scenarioindex = count++,
                    islastscenario = (i == tests.scenarios.Count() - 1),
                    testname = testname,
                    id = Guid.NewGuid().GetHashCode().ToString("X")
                };

                var configuration = new TestConfiguration()
                {
                    datacenters = datacenters,
                    frontends = frontends
                };

                var scenario = benchmark.CreateScenario(jsonParameters, configuration, coordinates);

                // use subconfiguration if specified
                if (scenario is IScenarioWithSubConfiguration s)
                {
                    configuration = s.SubConfiguration;
                }
                
                // fill in name as generated by scenario
                coordinates.scenarioname = (scenario is IScenarioWithDescriptiveName name) ?
                             $"{coordinates.scenarioindex:D3}-{name.Name}" : $"scenario-{coordinates.scenarioindex:D3}";

                yield return new ScenarioInfo {
                    scenario = scenario,
                    coordinates = coordinates,
                    configuration = configuration,
                    parameters = sc
                };
            }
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

        public void OnRobotMessage(int robotnumber, string message)
        {
            var robot = robots[robotnumber];
            var promise = robot.promise;
            robot.promise = null;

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

        private async Task<string> RunScenario(ScenarioInfo sinfo, CancellationToken token)
        {
            try
            {
                Broadcast("Start Scenario", sinfo.coordinates.scenarioname);

                return await sinfo.scenario.ConductorScript(this, token);
            }
            catch (Exception e)
            {
                return "ERROR: exception " + e.ToString();
            }
            finally
            {
                Broadcast("End Scenario", sinfo.coordinates.scenarioname);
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

 
    }
}