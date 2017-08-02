
using Orleans.Facet;
using System;
using System.Threading.Tasks;

namespace Orleans.EventSourcing.Transactions
{

    /// <summary>
    /// Facet with event-sourced state
    /// that respects Orleans transaction semantics
    /// </summary>
    /// <typeparam name="TState">The type of the state</typeparam>
    /// <typeparam name="TEvent">A common base class for the events</typeparam>
    public interface ITransactionalJournaledState2<TState, TEvent> : IGrainFacet
        where TState : class, new()
        where TEvent : class
    {
        /// <summary>
        /// The current state of the facet. 
        /// </summary>
        Task<TState> GetState();

        /// <summary>
        /// Raise an event. Increments the version and applies the event to the state.
        /// </summary>
        /// <param name="event">The event to raise</param>
        Task RaiseEvent(TEvent @event);

        /// <summary>
        /// The function that is called to apply an event to a state, mutating the state.  
        /// </summary>
        /// <para>
        /// By default, this is implemented as a dynamic call on the state object, 
        /// which chooses the best-matching overload of Apply(T evt) for the runtime type T (a subtype of TEvent). 
        /// It can be set to a custom function if desired, for example to get more type checking.
        /// All exceptions thrown by this function are caught and logged by the log view provider.
        /// </para>
        Action<TState, TEvent> ApplicationFunction { get; set; }
    }


}
