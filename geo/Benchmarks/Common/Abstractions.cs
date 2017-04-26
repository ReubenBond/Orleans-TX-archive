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

        // each benchmark supports running scenarios
        
        // a scenario can either be taken from a built-in list of predefined scenarios
        // or be specified using a json file.
        // we are relying much more on the latter ... we found it more convenient since
        // the scenario definitions change so quickly

        // built-in named scenarios
        IEnumerable<IScenario> BuiltinScenarios { get; }

        // factory for making a scenario based on json parameters
        IScenario CreateScenarioFromJson(JObject json, int seed);

    }


    public interface IScenario
    {
        /// <summary>
        /// A name for this scenario.
        /// </summary>
        string Name { get;  }

        /// <summary>
        /// The parameters that define this scenario
        /// </summary>
        string JsonParameters { get; }

        /// <summary>
        /// The number of robots used by this scenario.
        /// </summary>
        int NumRobots { get; }

        /// <summary>
        /// The code to run on the conductor.
        /// </summary>
        /// <param name="context">the conductor environment</param>
        /// <param name="token">for cancelling the script</param>
        Task<string> ConductorScript(IConductorContext context, CancellationToken token);

        /// <summary>
        /// The code to run on a robot when called by the conductor.
        /// </summary>
        /// <param name="context">the robot environment</param>
        /// <param name="robotnumber">the number of the robot called</param>
        /// <param name="parameters">parameters, e.g. a JSON string</param>
        Task<string> RobotScript(IRobotContext context, int robotnumber, string parameters);

    }



    /// <summary>
    /// Functionality available to conductor scripts.
    /// </summary>
    public interface IConductorContext
    {
        /// <summary>
        /// The number of robots available in this scenario.
        /// </summary>
        int NumRobots { get; }

        /// <summary>
        /// Calls a robot with the given parameters. The robot executes the robot script and returns a string.
        /// </summary>
        /// <param name="robotnumber">The number of the robot to call</param>
        /// <param name="parameters">optionally, a string parameter for the robot script</param>
        /// <returns></returns>
        Task<string> RunRobot(int robotnumber, string parameters = "");

        /// <summary>
        /// trace information to the conductor console and trace file.
        /// </summary>
        void Trace(string info);

        /// <summary>
        /// the data centers that are available to this scenario.
        /// </summary>
        string[] DataCenters { get; }
    }


    /// <summary>
    /// Functionality available to robot scripts.
    /// </summary>
    public interface IRobotContext
    {
        /// <summary>
        /// the number of this robot
        /// </summary>
        int RobotNumber { get; }

        /// <summary>
        // trace information to the loadgenerator trace file.
        /// </summary>
        void Trace(string info);  
    }






    /// <summary>
    /// Optionally, a scenario can implement this interface. 
    /// If it does, then the framework adjusts the log levels of all Orleans instances as specified.
    /// </summary>
    public interface IScenarioWithTracing
    {
        IEnumerable<KeyValuePair<string, Orleans.Runtime.Severity>> GetLogLevels();
    }
}
