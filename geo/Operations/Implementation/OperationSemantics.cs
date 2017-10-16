using Orleans.EventSourcing.Transactions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GeoBenchmarks.Operations.Implementation
{
    internal class StorageOperationOnState<TState> : IOperationSemantics<TState, IStorageOperation<TState>>
    {
        public void Apply(TState state, IStorageOperation<TState> @event)
        {
            dynamic s = state;
            dynamic e = @event;
            e.Execute(s);
        }

        public TResult Apply<TResult>(TState state, IStorageOperation<TState> @event)
        {
            dynamic s = state;
            dynamic e = @event;
            return (TResult)e.Execute(s);
        }

        public bool AreIndependent(IStorageOperation<TState> op1, IStorageOperation<TState> op2)
        {
            return op1.Key != op2.Key;
        }

        public static StorageOperationOnState<TState> Instance = new StorageOperationOnState<TState>();

    }

    internal class StorageOperationOnContainer<TState> : IOperationSemantics<Object, IStorageOperation<TState>>
    {
        public void Apply(Object container, IStorageOperation<TState> @event)
        {
            dynamic s = container;
            dynamic e = @event;
            s.Apply(e);
        }

        public TResult Apply<TResult>(Object container, IStorageOperation<TState> @event)
        {
            dynamic s = container;
            dynamic e = @event;
            return (TResult)s.Apply(e);
        }

        public bool AreIndependent(IStorageOperation<TState> op1, IStorageOperation<TState> op2)
        {
            return op1.Key != op2.Key;
        }

        public static StorageOperationOnContainer<TState> Instance = new StorageOperationOnContainer<TState>();

    }


}
