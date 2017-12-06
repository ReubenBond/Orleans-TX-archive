using Orleans;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations
{
    // We need at least one grain interface or grain implementation in the project
    // (otherwise, the Orleans code generator does not create serializers for our objects
    // and the dll is being ignored during silo startup)
    interface IDummy : IGrain
    {
    }

    class Dummy : Grain, IDummy
    {
    }
}
