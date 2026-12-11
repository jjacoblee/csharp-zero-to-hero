using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Configuration;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using M22.NetFramework.Support;
using Xunit;
#if USE_SOLUTIONS
using M22.NetFramework.Solutions;
#else
using M22.NetFramework.Exercises;
#endif

// On Windows every test in this file runs twice: once on .NET Framework 4.8 and once on .NET 10.
// The code is C# 7.3, so it is also what test code in a Framework code base looks like:
// namespaces with braces, usings at the top of every file, no records, no "is not null".

namespace M22.NetFramework.Tests
{
    public class Ex1_MoneyTests
    {
        [Fact]
        public void Ex1_Keeps_its_values()
        {
            var price = new Money(12.5m, "EUR");

            Assert.Equal(12.5m, price.Amount);
            Assert.Equal("EUR", price.Currency);
        }

        [Fact]
        public void Ex1_Refuses_a_null_currency()
        {
            Assert.Throws<ArgumentNullException>(() => new Money(1m, null));
        }

        [Fact]
        public void Ex1_Is_equal_by_value()
        {
            var a = new Money(12.5m, "EUR");
            var b = new Money(12.50m, "EUR");

            Assert.True(a.Equals(b));
            Assert.True(a.Equals((object)b));
            Assert.True(a == b);
            Assert.False(a != b);
            Assert.Equal(a.GetHashCode(), b.GetHashCode());
        }

        [Fact]
        public void Ex1_Differs_when_amount_or_currency_differs()
        {
            var a = new Money(12.5m, "EUR");

            Assert.False(a.Equals(new Money(12.5m, "USD")));
            Assert.True(a != new Money(13m, "EUR"));
            Assert.False(a.Equals("12.50 EUR"));
        }

        [Fact]
        public void Ex1_Handles_null_without_crashing()
        {
            var a = new Money(1m, "EUR");
            Money nothing = null;

            Assert.False(a.Equals(nothing));
            Assert.False(a == nothing);
            Assert.False(nothing == a);
            Assert.True(nothing == null);
            Assert.True(a != null);
        }

        [Fact]
        public void Ex1_Works_as_a_dictionary_key()
        {
            var stock = new Dictionary<Money, string> { { new Money(5m, "EUR"), "pen" } };

            Assert.Equal("pen", stock[new Money(5.0m, "EUR")]);
        }

        [Fact]
        public void Ex1_WithAmount_returns_a_changed_copy()
        {
            var original = new Money(10m, "EUR");

            var changed = original.WithAmount(15m);

            Assert.Equal(new Money(15m, "EUR"), changed);
            Assert.Equal(10m, original.Amount);
            Assert.NotSame(original, changed);
        }

        [Fact]
        public void Ex1_ToString_does_not_depend_on_the_language_of_the_PC()
        {
            var before = Thread.CurrentThread.CurrentCulture;
            Thread.CurrentThread.CurrentCulture = new System.Globalization.CultureInfo("de-DE");   // writes 12,50
            try
            {
                Assert.Equal("12.50 EUR", new Money(12.5m, "EUR").ToString());
                Assert.Equal("3.00 USD", new Money(3m, "USD").ToString());
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = before;
            }
        }
    }

    public class Ex2_ShippingTests
    {
        [Fact]
        public void Ex2_Letters_cost_by_weight_class()
        {
            Assert.Equal(1.00m, Shipping.Cost(new Letter(20)));
            Assert.Equal(2.50m, Shipping.Cost(new Letter(21)));
        }

        [Fact]
        public void Ex2_Parcels_cost_by_kilogram_and_more_when_fragile()
        {
            Assert.Equal(10.00m, Shipping.Cost(new Parcel(2.5m, false)));
            Assert.Equal(12.50m, Shipping.Cost(new Parcel(2.5m, true)));
        }

        [Fact]
        public void Ex2_Pallets_cost_per_box()
        {
            Assert.Equal(120.00m, Shipping.Cost(new Pallet(3)));
        }

        [Fact]
        public void Ex2_Null_and_unknown_items_are_refused_differently()
        {
            Assert.Throws<ArgumentNullException>(() => Shipping.Cost(null));
            var error = Assert.Throws<ArgumentException>(() => Shipping.Cost("a string"));
            Assert.IsNotType<ArgumentNullException>(error);
        }

        [Theory]
        [InlineData("30x40", 30, 40)]
        [InlineData("7X9", 7, 9)]
        [InlineData("100x1", 100, 1)]
        public void Ex2_TryParseSize_reads_valid_sizes(string text, int width, int height)
        {
            Assert.True(Shipping.TryParseSize(text, out var size));
            Assert.Equal((width, height), size);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("30")]
        [InlineData("30x")]
        [InlineData("x40")]
        [InlineData("30x40x50")]
        [InlineData("0x40")]
        [InlineData("30x-4")]
        [InlineData("wide x tall")]
        public void Ex2_TryParseSize_returns_false_and_zero_for_anything_else(string text)
        {
            Assert.False(Shipping.TryParseSize(text, out var size));
            Assert.Equal((0, 0), size);
        }
    }

    public class Ex3_SettingsTests
    {
        private static NameValueCollection App(params string[] pairs)
        {
            var settings = new NameValueCollection();
            for (var i = 0; i < pairs.Length; i += 2) settings.Add(pairs[i], pairs[i + 1]);
            return settings;
        }

        private static ConnectionStringSettingsCollection Connections(string name = "Shop", string value = "Server=.;Database=Shop")
        {
            var connections = new ConnectionStringSettingsCollection();
            if (name != null) connections.Add(new ConnectionStringSettings(name, value));
            return connections;
        }

        [Fact]
        public void Ex3_Reads_every_value_with_its_type()
        {
            var settings = SettingsReader.Read(
                App("Shop:StoreName", "Corner Shop", "Shop:PageSize", "50", "Shop:Maintenance", "True"),
                Connections());

            Assert.Equal("Corner Shop", settings.StoreName);
            Assert.Equal(50, settings.PageSize);
            Assert.True(settings.Maintenance);
            Assert.Equal("Server=.;Database=Shop", settings.ConnectionString);
        }

        [Fact]
        public void Ex3_Optional_values_have_defaults()
        {
            var settings = SettingsReader.Read(App("Shop:StoreName", "Corner Shop"), Connections());

            Assert.Equal(20, settings.PageSize);
            Assert.False(settings.Maintenance);
        }

        [Theory]
        [InlineData("abc")]
        [InlineData("0")]
        [InlineData("101")]
        [InlineData("")]
        public void Ex3_A_bad_page_size_is_an_error_that_names_the_key(string pageSize)
        {
            var error = Assert.Throws<ConfigurationErrorsException>(() =>
                SettingsReader.Read(App("Shop:StoreName", "Corner Shop", "Shop:PageSize", pageSize), Connections()));

            Assert.Contains("Shop:PageSize", error.Message);
        }

        [Fact]
        public void Ex3_A_bad_maintenance_flag_is_an_error_that_names_the_key()
        {
            var error = Assert.Throws<ConfigurationErrorsException>(() =>
                SettingsReader.Read(App("Shop:StoreName", "Corner Shop", "Shop:Maintenance", "yes"), Connections()));

            Assert.Contains("Shop:Maintenance", error.Message);
        }

        [Fact]
        public void Ex3_A_missing_store_name_is_an_error_that_names_the_key()
        {
            var error = Assert.Throws<ConfigurationErrorsException>(() => SettingsReader.Read(App(), Connections()));

            Assert.Contains("Shop:StoreName", error.Message);
        }

        [Fact]
        public void Ex3_A_missing_connection_string_is_an_error_that_names_it()
        {
            var error = Assert.Throws<ConfigurationErrorsException>(() =>
                SettingsReader.Read(App("Shop:StoreName", "Corner Shop"), Connections(name: "Other")));

            Assert.Contains("Shop", error.Message);
            Assert.Contains("onnection", error.Message);
        }

        [Fact]
        public void Ex3_Reads_the_real_App_config_of_this_project()
        {
            // ConfigurationManager finds the .config file that was copied next to the test program.
            var settings = SettingsReader.Read(ConfigurationManager.AppSettings, ConfigurationManager.ConnectionStrings);

            Assert.Equal("Corner Shop", settings.StoreName);
            Assert.Equal(25, settings.PageSize);
            Assert.False(settings.Maintenance);
            Assert.Contains("Database=Shop", settings.ConnectionString);
        }
    }

    public class Ex4_LibraryTests
    {
        // A source that does its waiting on the thread pool, like a database or HTTP call would.
        private static Func<Task<string>> Slow(string value, List<string> log = null)
        {
            return () => Task.Run(async () =>
            {
                if (log != null) lock (log) log.Add("start " + value);
                await Task.Delay(40);
                if (log != null) lock (log) log.Add("end " + value);
                return value;
            });
        }

        [Fact]
        public async Task Ex4_Returns_both_values_joined_by_a_space()
        {
            Assert.Equal("hello world", await Library.LoadBothAsync(Slow("hello"), Slow("world")));
        }

        [Fact]
        public async Task Ex4_Loads_one_after_the_other()
        {
            var log = new List<string>();

            await Library.LoadBothAsync(Slow("a", log), Slow("b", log));

            Assert.Equal(new[] { "start a", "end a", "start b", "end b" }, log);
        }

        [Fact]
        public void Ex4_A_caller_that_blocks_with_Result_does_not_deadlock()
        {
            using (var request = new RequestContext())
            {
                string result = null;

                // This is what a lot of old ASP.NET, WinForms and WPF code does: call an async
                // method from the request (or UI) thread and block until it is finished.
                var finished = request.TryRun(
                    () => result = Library.LoadBothAsync(Slow("hello"), Slow("world")).Result,
                    TimeSpan.FromSeconds(3));

                Assert.True(finished, "DEADLOCK: the request thread is blocked in .Result, and LoadBothAsync is waiting for that same thread to continue after an await.");
                Assert.Equal("hello world", result);
            }
        }
    }

    public class Ex5_ResolverTests
    {
        private interface INotRegistered { }

        [Fact]
        public void Ex5_GetService_returns_null_for_an_unknown_type_instead_of_throwing()
        {
            using (var resolver = CompositionRoot.Build())
            {
                Assert.Null(resolver.GetService(typeof(INotRegistered)));
                Assert.Empty(resolver.GetServices(typeof(INotRegistered)));
            }
        }

        [Fact]
        public void Ex5_The_clock_is_one_for_the_whole_application()
        {
            using (var resolver = CompositionRoot.Build())
            using (var request1 = resolver.BeginScope())
            using (var request2 = resolver.BeginScope())
            {
                var clock = resolver.GetService(typeof(IClock));

                Assert.IsType<SystemClock>(clock);
                Assert.Same(clock, request1.GetService(typeof(IClock)));
                Assert.Same(clock, request2.GetService(typeof(IClock)));
                Assert.Single(resolver.GetServices(typeof(IClock)));
            }
        }

        [Fact]
        public void Ex5_The_repository_is_one_per_request()
        {
            using (var resolver = CompositionRoot.Build())
            using (var request1 = resolver.BeginScope())
            using (var request2 = resolver.BeginScope())
            {
                var first = request1.GetService(typeof(IOrderRepository));

                Assert.IsType<InMemoryOrderRepository>(first);
                Assert.Same(first, request1.GetService(typeof(IOrderRepository)));
                Assert.NotSame(first, request2.GetService(typeof(IOrderRepository)));
            }
        }

        [Fact]
        public void Ex5_Controllers_are_new_each_time_and_share_the_requests_repository()
        {
            using (var resolver = CompositionRoot.Build())
            using (var request = resolver.BeginScope())
            {
                var a = (OrdersController)request.GetService(typeof(OrdersController));
                var b = (OrdersController)request.GetService(typeof(OrdersController));

                Assert.NotSame(a, b);
                Assert.Same(a.Orders, b.Orders);
                Assert.Same(a.Clock, b.Clock);
            }
        }

        [Fact]
        public void Ex5_Ending_the_request_disposes_what_the_request_created()
        {
            using (var resolver = CompositionRoot.Build())
            {
                IOrderRepository orders;
                using (var request = resolver.BeginScope())
                {
                    orders = (IOrderRepository)request.GetService(typeof(IOrderRepository));
                    Assert.False(orders.IsDisposed);
                }

                Assert.True(orders.IsDisposed);
            }
        }

        [Fact]
        public void Ex5_A_per_request_service_cannot_be_taken_from_the_root()
        {
            using (var resolver = CompositionRoot.Build())
            {
                // Without scope validation this would quietly create a repository that lives
                // for the whole application: the "captive dependency" bug of module 07.
                Assert.Throws<InvalidOperationException>(() => resolver.GetService(typeof(IOrderRepository)));
            }
        }

        [Fact]
        public void Ex5_The_adapter_refuses_a_null_container()
        {
            Assert.Throws<ArgumentNullException>(() => new ServiceProviderResolver(null));
        }
    }
}
