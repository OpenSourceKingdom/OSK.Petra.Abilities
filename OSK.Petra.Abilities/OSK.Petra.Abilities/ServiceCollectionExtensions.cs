using Microsoft.Extensions.DependencyInjection;
using OSK.Petra.Probabilities;
using System;

namespace OSK.Petra.Abilities;

public static class ServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddAbilitySystem()
        {
            return services;
        }   
    }
}
