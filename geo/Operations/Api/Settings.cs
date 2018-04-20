using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Operations.Implementation
{
    /// <summary>
    /// Settings that are propagated across operation executions.
    /// </summary>
    [Serializable]
    public class Settings
    {
        /// <summary>
        /// The implementation to use
        /// </summary>
        public GrainImplementations Implementation { get; set; }

        /// <summary>
        /// If non-null, this request is being traced through all calls
        /// </summary>
        public string TraceContext { get; set; }

        /// <summary>
        /// optionally, a partition oracle
        /// </summary>
        public IPartitionOracle PartitionOracle { get; set; }

        /// <summary>
        /// the maximum supported mode for the chosen grain implementation
        /// </summary>
        public ExecutionMode StorageMode
        {
            get
            {
                switch (Implementation)
                {
                    case GrainImplementations.Grain:
                    case GrainImplementations.JournaledGrain:
                    case GrainImplementations.BatchingGrain:
                        return ExecutionMode.Causal;

                    case GrainImplementations.TransactionalJournaledState:
                    case GrainImplementations.TransactionalState:
                        return ExecutionMode.Serializable;

                    default:
                        throw new NotImplementedException("missing case");
                }
            }
        }

        
    }
}
