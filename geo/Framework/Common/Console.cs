using GeoBenchmarks.Common;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace GeoBenchmarks.Common
{
    /// <summary>
    /// An interactive console for running tests. 
    /// Can be instantiated to work in various environments, by customizing the
    /// write-line and read-line actions
    /// </summary>
    public class Console
    {
        private void PrintUsage(Action<string> wl)
        {
            wl("--------------Usage");
            wl("- wait until all load generators are connected");
            wl("- enter a json test specification to execute one or more scenarios. ");
            wl("(this can be repeated to queue multiple test specifications). ");
            wl("--------------Usage (commands)");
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



        // -------- test definition format used internally, after parsing, and creating benchmark object
        public class TestSpec
        {
            public string testname;
            public IBenchmark benchmark;
            public TestSpecification spec;
        }
   
      

        public TestSpec SelectScenario()
        {
            while (true)
            {
                var command = rl();

                if (command == "quit")
                    return null;

                else if (command.Trim().StartsWith("{"))
                {
                    // it's a json description
                    try
                    {
                        var tests = JsonConvert.DeserializeObject<TestSpecification>(command);

                        var bm = tests.benchmark.Create();
                        var bmname = bm.Name;
                       
                        var testname = string.Format("{1}-{0:o}", DateTime.UtcNow, bmname);

                        if (tests.prototype != null)
                        {
                            foreach (var o in tests.scenarios)
                            {
                                // copy all the parameters from the prototype that are not already defined
                                foreach (var kvp in tests.prototype)
                                    if (o.Property(kvp.Key) == null)
                                        o[kvp.Key] = kvp.Value;
                            }
                        }

                        return new TestSpec()
                        {
                            testname = testname,
                            benchmark = bm,
                            spec = tests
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
