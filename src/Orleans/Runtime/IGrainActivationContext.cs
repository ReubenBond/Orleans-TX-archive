using System;
using Orleans.Core;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace Orleans.Runtime
{
    /// <summary>
    /// The context associated with the current grain activation.
    /// </summary>
    public interface IGrainActivationContext
    {
        /// <summary>Gets the .NET type of the grain activation instance.</summary>
        Type GrainType { get; }

        /// <summary>Gets the identity of the grain activation.</summary>
        IGrainIdentity GrainIdentity { get; }

        /// <summary>Gets the <see cref="IServiceProvider"/> that provides access to the grain's service container.</summary>
        IServiceProvider GrainServices { get; }

        GrainReference GrainReference { get; }

        Grain GrainInstance { get; }

        /// <summary>
        /// Gets or sets a key/value collection that can be used to share data within the scope of this grain activation.
        /// </summary>
        IDictionary<object, object> Items { get; }

        /// <summary>Subscribe to the grain activation lifecycle.</summary>
        /// <param name="onActivate">Function to call when activating the grain.</param>
        /// <param name="onDeactivate">Function to call when deactivating the grain.</param>
        void SubscribeToActivation(Func<IGrainActivationContext, Task> onActivate, Func<IGrainActivationContext, Task> onDeactivate);

        void DeactivateOnIdle();
    }
}