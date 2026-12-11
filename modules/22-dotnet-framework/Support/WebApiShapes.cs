using System;
using System.Collections.Generic;

namespace M22.NetFramework.Support
{
    // The two interfaces below are copies of the ones in ASP.NET Web API 2
    // (namespace System.Web.Http.Dependencies). They are repeated here so that this module does not
    // need the whole web framework. MVC 5 has a smaller cousin: System.Web.Mvc.IDependencyResolver.

    /// <summary>Something that can hand out services. Disposing it ends its lifetime.</summary>
    public interface IDependencyScope : IDisposable
    {
        /// <summary>The service, or null when the type is not registered. Must not throw.</summary>
        object GetService(Type serviceType);

        /// <summary>Every registration of the type, or an empty sequence. Must not return null.</summary>
        IEnumerable<object> GetServices(Type serviceType);
    }

    /// <summary>The application-wide resolver. The framework calls BeginScope once per request.</summary>
    public interface IDependencyResolver : IDependencyScope
    {
        IDependencyScope BeginScope();
    }

    // ----- A tiny application to wire up ---------------------------------------------------------

    public interface IClock
    {
        DateTime UtcNow { get; }
    }

    public sealed class SystemClock : IClock
    {
        public DateTime UtcNow { get { return DateTime.UtcNow; } }
    }

    public interface IOrderRepository
    {
        int Add(string product);
        IReadOnlyList<string> All();
        bool IsDisposed { get; }
    }

    /// <summary>Stands in for something that holds a database connection: one per request, disposed at its end.</summary>
    public sealed class InMemoryOrderRepository : IOrderRepository, IDisposable
    {
        private readonly List<string> _orders = new List<string>();

        public bool IsDisposed { get; private set; }

        public int Add(string product)
        {
            _orders.Add(product);
            return _orders.Count;
        }

        public IReadOnlyList<string> All()
        {
            return _orders;
        }

        public void Dispose()
        {
            IsDisposed = true;
        }
    }

    /// <summary>A controller as the framework would create it: its dependencies arrive through the constructor.</summary>
    public sealed class OrdersController
    {
        public OrdersController(IOrderRepository orders, IClock clock)
        {
            Orders = orders;
            Clock = clock;
        }

        public IOrderRepository Orders { get; }

        public IClock Clock { get; }
    }
}
