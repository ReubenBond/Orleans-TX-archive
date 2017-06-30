using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GeoBenchmarks.Operations
{
    public enum GrainImplementations
    {
        Grain,
        JournaledGrain,
        TransactionalState,
        TransactionalJournaledState,
        TheNewOne // todo
    }

}
