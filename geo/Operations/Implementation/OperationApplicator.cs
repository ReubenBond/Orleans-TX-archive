using Orleans.EventSourcing.Transactions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GeoBenchmarks.Operations.Implementation
{
    internal class OperationApplicator : IOperationApplicator<Object, Object>
    {
        public void Apply(Object state, Object @event)
        {
            dynamic s = state;
            dynamic e = @event;
            e.Execute(s);
        }

        public TResult Apply<TResult>(Object state, Object @event)
        {
            dynamic s = state;
            dynamic e = @event;
            return (TResult)e.Execute(s);
        }

        public static OperationApplicator Instance = new OperationApplicator();

    }
}
