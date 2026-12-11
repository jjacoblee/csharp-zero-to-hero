using System;
using System.Collections.Generic;
using M22.NetFramework.Support;
using Microsoft.Extensions.DependencyInjection;

namespace M22.NetFramework.Solutions
{
    // EXERCISE 5a: ASP.NET on .NET Framework has no built-in container. It asks an object that
    //   implements IDependencyResolver (Support/WebApiShapes.cs, the same shape as in Web API 2)
    //   for controllers and services. Write the adapter that answers from a modern container:
    //   - GetService: the service, or NULL when the type is not registered (never an exception)
    //   - GetServices: all registrations of the type; an empty sequence when there are none
    //   - BeginScope: a new scope, called by the framework once per HTTP request. Scoped services
    //     live as long as that scope and are disposed with it
    //   - Dispose: dispose the container (the root resolver), or the scope
    public sealed class ServiceProviderResolver : IDependencyResolver
    {
        private readonly IServiceProvider _provider;

        public ServiceProviderResolver(IServiceProvider provider)
        {
            if (provider == null) throw new ArgumentNullException(nameof(provider));
            _provider = provider;
        }

        public object GetService(Type serviceType)
        {
            return _provider.GetService(serviceType);
        }

        public IEnumerable<object> GetServices(Type serviceType)
        {
            return _provider.GetServices(serviceType);
        }

        public IDependencyScope BeginScope()
        {
            return new Scope(_provider.CreateScope());
        }

        public void Dispose()
        {
            (_provider as IDisposable)?.Dispose();
        }

        private sealed class Scope : IDependencyScope
        {
            private readonly IServiceScope _scope;

            public Scope(IServiceScope scope)
            {
                _scope = scope;
            }

            public object GetService(Type serviceType)
            {
                return _scope.ServiceProvider.GetService(serviceType);
            }

            public IEnumerable<object> GetServices(Type serviceType)
            {
                return _scope.ServiceProvider.GetServices(serviceType);
            }

            public void Dispose()
            {
                _scope.Dispose();
            }
        }
    }

    public static class CompositionRoot
    {
        // EXERCISE 5b: The composition root: the ONE place where the application's objects are wired
        //   together (in a Framework web app it is called from Global.asax or Startup). Register
        //     IClock            -> SystemClock               one for the whole application
        //     IOrderRepository  -> InMemoryOrderRepository   one per request (scope)
        //     OrdersController                               a new one every time
        //   and return a ServiceProviderResolver over the built container. Ask the container to
        //   check scopes, so that a scoped service resolved outside a scope is an error.
        public static IDependencyResolver Build()
        {
            var services = new ServiceCollection();
            services.AddSingleton<IClock, SystemClock>();
            services.AddScoped<IOrderRepository, InMemoryOrderRepository>();
            services.AddTransient<OrdersController>();

            var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
            return new ServiceProviderResolver(provider);
        }
    }
}
