using FluentValidation;
using Forge.Application.Common;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace Forge.Application
{
    public static class ApplicationServiceCollectionExtensions
    {
        public static IServiceCollection AddForgeApplication(this IServiceCollection services)
        {
            var assembly = typeof(ApplicationServiceCollectionExtensions).Assembly;

            services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(assembly));
            services.AddValidatorsFromAssembly(assembly);
            services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));

            return services;
        }
    }
}
