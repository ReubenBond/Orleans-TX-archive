using GeoBenchmarks.Common;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Hello.Benchmarks
{
    public abstract class HelloParameters : BaseParameters
    {
        public abstract IScenario CreateScenario();

        private static JsonSerializerSettings jsonSettings = new JsonSerializerSettings()
        {
            TypeNameHandling = TypeNameHandling.Auto,
            MissingMemberHandling = MissingMemberHandling.Ignore
        };


        public virtual string ToJson()
        {
            return JsonConvert.SerializeObject(this, typeof(HelloParameters), jsonSettings);
        }

        public static HelloParameters Parse(string parameters)
        {
            return JsonConvert.DeserializeObject<HelloParameters>(parameters, jsonSettings);
        }

    }
}
