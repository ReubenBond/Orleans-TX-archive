using GeoBenchmarks.Common;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace GeoBenchmarks
{
    /// <summary>
    /// An interactive console for running tests. 
    /// Can be instantiated to work in various environments, by customizing the
    /// write-line and read-line actions
    /// </summary>
    public class Console
    {
        BenchmarkList benchmarks = new BenchmarkList();

        private void PrintUsage(Action<string> wl)
        {
            wl("--------------Usage");
            wl("- wait until all load generators are connected");
            wl("- enter a json test specification to execute one or more scenarios. ");
            wl("(this can be repeated to queue multiple test specifications). ");
            wl("--------------Usage (commands)");
            wl("- enter 'list' to list all available benchmarks");
            wl("- enter 'quit' to exit console (to reconnect, reload in browser afterwards)");
            wl("- enter 'cancel' to stop after the current scenario is finished");
            wl("- enter 'kill' to forcefully stop the current scenario (may leave in bad state)");
        }

        Action<string> wl;
        Func<string> rl;


        public Console(Action<string> wl, Func<string> rl)
        {
            this.wl = wl;
            this.rl = rl;
        }

        public void Welcome()
        {
            wl("Welcome to the Benchmark Console.");
            PrintUsage(wl);
            wl("");
        }



        // -------- test definition format used internally, after parsing
        public class TestSpec
        {
            public string testname;
            public IBenchmark benchmark;
            public IReadOnlyList<JObject> scenarios;
        }
   


        public TestSpec SelectScenario()
        {
            while (true)
            {
                var command = rl();

                if (command == "quit")
                    return null;

                else if (command == "list") {
                   foreach (var bm in benchmarks.Benchmarks)
                      wl(bm.Name);
                   wl("");
                }

                else if (command.Trim().StartsWith("{"))
                {
                    // it's a json description
                    try
                    {
                        var tests = JsonTestSpecification.Parse(command);

                        var bmname = tests.benchmark;
                        var bm = benchmarks.ByName(bmname);
                        var testname = string.Format("{1}-{0:o}", DateTime.UtcNow, bmname);

                        var scenarios = tests.GetScenarioParameters(testname).ToList();

                        return new TestSpec()
                        {
                            testname = testname,
                            benchmark = bm,
                            scenarios = scenarios
                        };
                    }
                    catch (JsonReaderException jre)
                    {
                        wl("Json Error:");
                        wl(jre.Message);
                    }
                    catch (Exception e)
                    {
                        wl("Exception in Conductor:");
                        wl(e.ToString());
                    }
                }
            }
        }
    }
}
