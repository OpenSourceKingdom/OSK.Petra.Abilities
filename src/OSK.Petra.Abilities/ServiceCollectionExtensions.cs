using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using OSK.Petra.Abilities.Internal.Services;
using OSK.Petra.Abilities.Ports;
using OSK.Petra.Probabilities.Ports;
using System;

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
        /// <item>The system needs an <see cref="IProbabilityRoller"/>, which you can register with <c>AddProbabilities</c>, or pass to the overload that takes one.</item>
        /// </list>
        /// </remarks>
        /// <returns>The same service collection, for chaining.</returns>
        public IServiceCollection AddAbilitySystem()
        {
            services.TryAddSingleton<IAbilitySystem, AbilitySystem>();

            return services;
        }

        /// <summary>
        /// Registers <see cref="IAbilitySystem"/> as a singleton that uses the given roller for chance rolls, instead of one from the container.
        /// </summary>
        /// <remarks>
        /// 💡Notes:
        /// <list type="bullet">
        /// <item>If an ability system is already registered, it's kept and the roller isn't used.</item>
        /// </list>
        /// </remarks>
        /// <param name="probabilityRoller">The roller the system uses for ability and effect chance rolls.</param>
        /// <returns>The same service collection, for chaining.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="probabilityRoller"/> is null.</exception>
        public IServiceCollection AddAbilitySystem(IProbabilityRoller probabilityRoller)
        {
            if (probabilityRoller is null)
            {
                throw new ArgumentNullException(nameof(probabilityRoller));
            }

            services.TryAddSingleton<IAbilitySystem>(serviceProvider => new AbilitySystem(probabilityRoller, serviceProvider));

            return services;
        }
    }
}
