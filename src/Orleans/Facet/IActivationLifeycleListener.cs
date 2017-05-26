using Orleans.Runtime;
using System.Threading.Tasks;

namespace Orleans.Facet
{
    /// <summary>
    /// Indicates that the facet needs binding to the grain lifecycle events
    /// </summary>
    public interface IActivationLifeycleListener
    {
        Task OnActivateAsync(IGrainActivationContext context);

        // we might want to only notify when grain is bound, but maybe remove the deactivation 
        // notification (because the facet subscribe itself to deactivation notification once it was notified it's 
        // bound), it's up to us to design in the future.
        Task OnDeactivateAsync(IGrainActivationContext context);
    }
}
