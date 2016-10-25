using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace GeoBenchmarks.Common
{
   
    public interface IBenchmark  
    {
        // the name of this benchmark
        string Name { get; }

        // built-in named scenarios
        IEnumerable<IScenario> BuiltinScenarios { get; }

        // constructor for making a scenario based on json parameters
        IScenario CreateScenarioFromJson(JObject json, int seed);

    }

    public interface IScenario
    {
        string Name { get;  }

        int NumRobots { get; }

        Task<string> ConductorScript(IConductorContext context, CancellationToken token);

        Task<string> RobotScript(IRobotContext context, int workernumber, string parameters);

        string JsonParameters { get; }
    }

    public interface IScenarioWithTracing
    {
        IEnumerable<KeyValuePair<string, Orleans.Runtime.Severity>> GetLogLevels();
    }



    public interface IConductorContext
    {
        int NumRobots { get; }

        Task<string> RunRobot(int robotnumber, string parameters = "");

        // trace an event to the conductor console
        void Trace(string info);

        string[] DataCenters { get; }
    }

 

    public interface IRobotContext
    {
    

        // the number of this robot
        int RobotNumber { get; }

        // trace an event to the loadgenerator trace file
        void Trace(string info);

        //DEPRECATED - from a time when lg was physically separate from front end
        //send an http request to the service. The task finishes after the response has been processed.
        //each robot can optionally return a string encoded result back to the conductor.
        Task<string> ServiceRequest(ISimpleRequest request);
    }
 
 


}
