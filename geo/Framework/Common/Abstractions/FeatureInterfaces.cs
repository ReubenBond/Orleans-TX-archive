using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GeoBenchmarks.Common
{
    /// <summary>
    /// Optionally, a scenario can implement this interface. 
    /// If it does, then the framework adjusts the log levels of all Orleans instances as specified.
    /// </summary>
    public interface IScenarioWithTracing
    {
        IEnumerable<KeyValuePair<string, Orleans.Runtime.Severity>> GetLogLevels();
    }

    /// <summary>
    /// Optionally, a scenario can implement this interface. 
    /// If it does, then the framework uses the given subconfiguration
    /// </summary>
    public interface IScenarioWithSubConfiguration
    {
        TestConfiguration SubConfiguration { get;  }
    }

    /// <summary>
    /// Optionally, a scenario can implement this interface. 
    /// If it does, then the framework uses the given subconfiguration
    /// </summary>
    public interface IScenarioWithDescriptiveName
    {
        string Name { get; }
    }

    /// <summary>
    /// Optionally, a benchmark can implement this interface. 
    /// This generates a powerquery that can read the json result files, 
    /// and is suitable for use in Excel or Power BI
    /// </summary>
    public interface ISupportsPowerQuery
    {
        void GeneratePowerQuery(PowerQueryBuilder start);
    }


}
