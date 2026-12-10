using Microsoft.Extensions.DependencyInjection;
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
