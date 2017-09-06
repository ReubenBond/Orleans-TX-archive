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

    /// <summary>
    /// The interface for benchmark definitions. A benchmark is essentially a scenario factory.
    /// </summary>
    public interface IBenchmark
    {
        /// <summary>
        /// the name of this benchmark. Used as a prefix for automatically generated testnames.
        /// </summary>
        string Name { get; }

        /// <summary>
        /// factory for making a scenario 
        /// </summary>
        IScenario CreateScenario(string jsonParameters, TestConfiguration configuration, TestCoordinates coordinates);

    }


    /// <summary>
    /// A scenario encapsulates all functionality (parameters, code) needed for an individual run.
    /// </summary>
    public interface IScenario
    {
        /// <summary>
        /// The number of robots used by this scenario. The deployment framework distributes
        /// these robots over all load generators in all datacenters.
        /// </summary>
        int NumRobots { get; }

        /// <summary>
        /// The code to run on the conductor.
        /// </summary>
        /// <param name="context">the conductor environment</param>
        /// <param name="token">for cancelling the scenario</param>
        /// <returns>a string describing the outcome. If this string is a JSON object, the result 
        /// is stored to the configured result storage location.</returns>
        Task<string> ConductorScript(IConductorContext context, CancellationToken token);

        /// <summary>
        /// The code to run on a robot when called by the conductor.
        /// </summary>
        /// <param name="context">the robot environment</param>
        /// <param name="robotnumber">the number of the robot called</param>
        /// <param name="parameters">parameters, e.g. a JSON string</param>
        Task<string> RobotScript(IRobotContext context, int robotnumber, string parameters);
    }

    public interface ITestContext
    {
        TestConfiguration Configuration { get; }

        TestCoordinates Coordinates { get; }
    }


    /// <summary>
    /// Functionality available to conductor scripts.
    /// </summary>
    public interface IConductorContext : ITestContext
    {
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
    }


    /// <summary>
    /// Functionality available to robot scripts.
    /// </summary>
    public interface IRobotContext : ITestContext, ITracingRobotContext
    {
        /// <summary>
        /// Can store state in robots, survives between multiple calls to the robot
        /// </summary>
        object State { get; set; }
    }

    public interface ITracingRobotContext
    {
        /// <summary>
        // trace information to the loadgenerator trace file.
        /// </summary>
        void Trace(string info);

        /// <summary>
        /// The number of the robot this client is running on
        /// </summary>
        int RobotNumber { get; }

        /// <summary>
        /// The id of this client (used for tracing)
        /// </summary>
        string Id { get; }
    }
}
