using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GeoBenchmarks.Common
{

    /// <summary>
    /// This class represents a JSON test specification format as entered into conductor console
    /// </summary>
    /// <example>
    ///      {
    ///          benchmark : "mybenchmark",
    ///          datacenters : ["uswest","useast"],
    ///          prototype : {
    ///              "commonparam" : 1,
    ///              "otherparam" : "aa"
    ///          }
    ///          scenarios : [
    ///                        { "aparam" : 2 },
    ///                        { "aparam" : 3 }
    ///                        { "aparam" : 4 , "otherparam" : "df" }
    ///                      ]
    ///      }
    /// </example>
    public class JsonTestSpecification
    {
        /// <summary>
        /// The full type name of the benchmark to use for this test
        /// </summary>
        /// <example>"Hello.Benchmarks.Benchmark"</example>
        public string benchmarktype;

        /// <summary>
        /// The assembly containing the benchmark to use for this test
        /// </summary>
        /// <example>"Hello.Benchmarks"</example>
        public string benchmarkassembly;

        /// <summary>
        /// A JSON object defining common parameters to use for all scenarios
        /// </summary>
        public JObject prototype;

        /// <summary>
        /// A list with one entry per scenario to run, providing parameters to use for each
        /// </summary>
        public List<JObject> scenarios;


        /// <summary>
        /// To parse a JSON test specification we just use standard deserialization.
        /// </summary>
        public static JsonTestSpecification Parse(string jsonString)
        {
            return JsonConvert.DeserializeObject<JsonTestSpecification>(jsonString);
        }

        /// <summary>
        /// Gets the parameters for all scenarios for this test.
        /// </summary>
        /// <param name="testname">The testname</param>
        public IEnumerable<JObject> GetScenarioParameters(string testname)
        {
            foreach (var o in scenarios)
            {
                // copy all the parameters from the prototype that are not already defined
                if (prototype != null)
                    foreach (var kvp in prototype)
                        if (o.Property(kvp.Key) == null)
                            o[kvp.Key] = kvp.Value;

                // copy the testname into the scenario parameter
                o[nameof(BaseParameters.testname)] = testname;

                yield return o;
            }
        }

     }
}
