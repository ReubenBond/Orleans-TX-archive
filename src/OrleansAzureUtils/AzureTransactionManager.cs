/*
Project Orleans Cloud Service SDK ver. 1.0
 
Copyright (c) Microsoft Corporation
 
All rights reserved.
 
MIT License

Permission is hereby granted, free of charge, to any person obtaining a copy of this software and 
associated documentation files (the ""Software""), to deal in the Software without restriction,
including without limitation the rights to use, copy, modify, merge, publish, distribute, sublicense,
and/or sell copies of the Software, and to permit persons to whom the Software is furnished to do so,
subject to the following conditions:

The above copyright notice and this permission notice shall be included in all copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED *AS IS*, WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO
THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS
OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT,
TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.
*/

using System;
using System.Diagnostics;
using System.Globalization;
using Microsoft.WindowsAzure.ServiceRuntime;

using Orleans.AzureUtils;
using Orleans.Runtime.Configuration;
using Orleans.Runtime;
using Orleans.Runtime.Host;
using System.IO;


namespace Orleans.Transactions.Host
{
    /// <summary>
    /// Wrapper class for an Orleans Transaction Manager running in the current host process.
    /// </summary>
    public class AzureTransactionManager
    {
        /// <summary>
        /// The name of the configuration key value for locating the DataConnectionString setting from the Azure configuration for this role.
        /// Defaults to <c>DataConnectionString</c>
        /// </summary>
        public string DataConnectionConfigurationSettingName { get; set; }

        
        private TransactionManagerHost host;
        private readonly TraceLogger logger;

        /// <summary>
        /// Constructor
        /// </summary>
        public AzureTransactionManager()
        {
            DataConnectionConfigurationSettingName = AzureConstants.DataConnectionConfigurationSettingName;

            logger = TraceLogger.GetLogger("OrleansAzureTM", TraceLogger.LoggerType.Runtime);
        }

        #region Azure RoleEntryPoint methods

        /// <summary>
        /// Initialize this Orleans TM for execution with the current Azure deploymentId and role instance
        /// </summary>
        /// <returns><c>true</c> is the TM startup was successfull</returns>
        public bool Start()
        {
            return Start(RoleEnvironment.DeploymentId, RoleEnvironment.CurrentRoleInstance, null);
        }

        /// <summary>
        /// Initialize this Orleans TM for execution with the specified Azure deploymentId and role instance
        /// </summary>
        /// <param name="deploymentId">Azure DeploymentId this TM is running under</param>
        /// <param name="myRoleInstance">Azure role instance info this TM is running under</param>
        /// <returns><c>true</c> is the TM startup was successfull</returns>
        public bool Start(string deploymentId, RoleInstance myRoleInstance)
        {
            return Start(deploymentId, myRoleInstance, null);
        }

        /// <summary>
        /// Initialize this Orleans TM for execution with the specified Azure deploymentId and role instance
        /// </summary>
        /// <param name="deploymentId">Azure DeploymentId this TM is running under</param>
        /// <param name="myRoleInstance">Azure role instance info this TM is running under</param>
        /// <param name="config">If null, Config data will be read from TM config file as normal, otherwise use the specified config data.</param>
        /// <returns><c>true</c> is the silo startup was successfull</returns>
        public bool Start(string deploymentId, RoleInstance myRoleInstance, FileInfo config)
        {
            if (string.IsNullOrWhiteSpace(deploymentId))
                throw new ArgumentException("deploymentId is null or whitespace", "deploymentId");
            
            if (myRoleInstance == null)
                throw new ArgumentException("myRoleInstance is null", "myRoleInstance");
            
            // Program ident
            Trace.TraceInformation("Starting {0} v{1}", this.GetType().FullName, RuntimeVersion.Current);

            // Read endpoint info for this instance from Azure config
            string instanceName = AzureConfigUtils.GetInstanceName(myRoleInstance);

            // Configure this Orleans silo instance

            if (config == null)
            {
                host = new TransactionManagerHost(instanceName);
                host.LoadOrleansConfig(); // Load config from file + Initializes logger configurations
            }
            else
            {
                host = new TransactionManagerHost(instanceName, config); // Use supplied config file + Initializes logger configurations
            }

            var connectionString = RoleEnvironment.GetConfigurationSettingValue(DataConnectionConfigurationSettingName);

            AzureClient.Initialize();

            // Initialise this Orleans silo instance
            host.SetDeploymentId(deploymentId, connectionString);

            host.InitializeOrleansTM();
            logger.Info("Successfully initialized Orleans TM '{0}'.", host.Name);
            return StartTM();
        }

        private RoleInstanceEndpoint GetEndpointInfo(RoleInstance roleInstance, string endpointName)
        {
            try
            {
                return roleInstance.InstanceEndpoints[endpointName];
            }
            catch (Exception exc)
            {
                var errorMsg = string.Format("Unable to obtain endpoint info for role {0} from role config parameter {1} -- Endpoints defined = [{2}]",
                    roleInstance.Role.Name, endpointName, string.Join(", ", roleInstance.InstanceEndpoints)); 

                logger.Error(ErrorCode.TransactionManager_TMEndpointConfigError, errorMsg, exc);
                throw new OrleansException(errorMsg, exc);
            }
        }

        /// <summary>
        /// Makes this Orleans TM begin executing and become active.
        /// Note: This method call will only return control back to the caller when the TM is shutdown.
        /// </summary>
        public void Run()
        {
            logger.Info("OrleansAzureHost entry point called");

            // Hook up to receive notification of Azure role stopping events
            RoleEnvironment.Stopping += HandleAzureRoleStopping;

            if (host.IsStarted)
                host.WaitForOrleansTMShutdown();
            
            else
                throw new ApplicationException("TM failed to start correctly - aborting");
        }

        /// <summary>
        /// Stop this Orleans TM executing.
        /// </summary>
        public void Stop()
        {
            logger.Info("Stopping {0}", this.GetType().FullName);
            RoleEnvironment.Stopping -= HandleAzureRoleStopping;
            host.StopOrleansTM();
            logger.Info("Orleans TM '{0}' shutdown.", host.Name);
        }

        #endregion

        private bool StartTM()
        {
            logger.Info("Starting Orleans Transaction Manager");

            bool ok = host.StartOrleansTM();

            if (ok)
                logger.Info("Successfully started Orleans Transaction Manager '{0}'.", host.Name);
            else
                logger.Error(ErrorCode.TransactionManager_TMFailedToStart, string.Format("Failed to start Orleans Transaction Manager '{0}'.", host.Name));
            
            return ok;
        }

        private void HandleAzureRoleStopping(object sender, RoleEnvironmentStoppingEventArgs e)
        {
            // Try to perform gracefull shutdown of TM when we detect Azure role instance is being stopped
            logger.Info("HandleAzureRoleStopping - starting to shutdown Transaction Manager");
            host.StopOrleansTM();
        }
    }
}
