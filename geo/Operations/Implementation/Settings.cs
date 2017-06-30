using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GeoBenchmarks.Operations.Implementation
{
    [Serializable]
    public class Settings
    {
        /// <summary>
        /// If true, all composed operations run non-transactionally, and all storage is non-transactional
        /// </summary>
        public bool AllTransactionsDisabled {
            get
            {
                switch (Implementation)
                {
                    case GrainImplementations.Grain:
                    case GrainImplementations.JournaledGrain:
                    default:
                        return true;
                    case GrainImplementations.TransactionalJournaledState:
                    case GrainImplementations.TransactionalState:
                    case GrainImplementations.TheNewOne:
                        return false;
                }
            }
        }


        public GrainImplementations Implementation;

      
    }
}
