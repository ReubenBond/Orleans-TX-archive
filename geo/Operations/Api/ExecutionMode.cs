using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GeoBenchmarks.Operations
{
    public enum ExecutionMode
    {
        /// <summary>
        /// Executes with causality guarantees, but no atomicity or isolation
        /// </summary>
        Causal,

        /// <summary>
        /// Executes with causality and atomicity guarantees, but no isolation
        /// </summary>
        Atomic,

        /// <summary>
        /// Executes with full causality, atomicity, and isolation guarantees
        /// </summary>
        Serializable,
    }
}
