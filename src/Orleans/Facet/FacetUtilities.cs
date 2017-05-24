using Orleans.Runtime;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace Orleans.Facet
{
    public static class FacetUtilities
    {
        public static ParameterInfo BindToConstructorParameter(IGrainActivationContext grainActivationContext, Type facetType)
        {
            var constructor = grainActivationContext.GrainType.GetConstructors(BindingFlags.Public | BindingFlags.Instance).FirstOrDefault();
            if (constructor == null) throw new InvalidOperationException("Could not find appropriate constructor");

            List<string> configuredFacets;
            object item;
            if (grainActivationContext.Items.TryGetValue("Facets", out item))
            {
                configuredFacets = (List<string>)item;
            }
            else
            {
                configuredFacets = new List<string>(1);

            }

            var parameter = constructor.GetParameters()
                    .Where(pi => facetType == pi.ParameterType)
                    //.Where(pi => facetType.IsAssignableFrom(pi.ParameterType))
                    .Where(pi => !configuredFacets.Contains(pi.Name)) // skip already configured facets
                    .FirstOrDefault();

            if (parameter == null) throw new InvalidOperationException("Could not find appropriate parameter in constructor");

            configuredFacets.Add(parameter.Name);
            grainActivationContext.Items["Facets"] = configuredFacets;
            return parameter;
        }
    }
}
