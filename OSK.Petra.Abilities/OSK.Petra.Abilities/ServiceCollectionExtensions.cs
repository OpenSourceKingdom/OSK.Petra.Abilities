using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using OSK.Petra.Abilities.Internal.Services;
using OSK.Petra.Abilities.Ports;

namespace OSK.Petra.Abilities;

public static class ServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Registers <see cref="IAbilitySystem"/> as a singleton.
        /// </summary>
        /// <remarks>
        /// 💡Notes:
        /// <list type="bullet">
        /// <item>The system needs an <see cref="Probabilities.Ports.IProbabilityRoller"/>, which you can register with <c>AddProbabilities</c>.</item>
        /// </list>
        /// </remarks>
        /// <returns>The same service collection, for chaining.</returns>
        public IServiceCollection AddAbilitySystem()
        {
            services.TryAddSingleton<IAbilitySystem, AbilitySystem>();

            return services;
        }
    }
}
