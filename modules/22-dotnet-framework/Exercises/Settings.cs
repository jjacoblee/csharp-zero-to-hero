using System;
using System.Collections.Specialized;
using System.Configuration;

namespace M22.NetFramework.Exercises
{
    /// <summary>The shop's settings as one typed, validated object (given).</summary>
    public sealed class ShopSettings
    {
        public ShopSettings(string storeName, int pageSize, bool maintenance, string connectionString)
        {
            StoreName = storeName;
            PageSize = pageSize;
            Maintenance = maintenance;
            ConnectionString = connectionString;
        }

        public string StoreName { get; }
        public int PageSize { get; }
        public bool Maintenance { get; }
        public string ConnectionString { get; }
    }

    public static class SettingsReader
    {
        // EXERCISE 3: On .NET Framework, configuration is the XML file web.config / App.config, read
        //   through ConfigurationManager. Everything in it is a STRING. Turn it into a ShopSettings:
        //     appSettings "Shop:StoreName"    required
        //     appSettings "Shop:PageSize"     optional, default 20; must be a whole number 1..100
        //     appSettings "Shop:Maintenance"  optional, default false; must be true or false
        //     connectionStrings "Shop"        required
        //   Anything missing or invalid: throw ConfigurationErrorsException with a message that
        //   contains the key (or the connection string name), so the person fixing it knows where.
        public static ShopSettings Read(NameValueCollection appSettings, ConnectionStringSettingsCollection connectionStrings)
        {
            throw new NotImplementedException("TODO");
        }
    }
}
