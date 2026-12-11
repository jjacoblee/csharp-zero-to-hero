using System.Collections.Specialized;
using System.Configuration;

namespace M22.NetFramework.Solutions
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
            var storeName = appSettings["Shop:StoreName"];
            if (string.IsNullOrWhiteSpace(storeName))
            {
                throw new ConfigurationErrorsException("appSettings key 'Shop:StoreName' is missing.");
            }

            var pageSize = 20;
            var pageSizeText = appSettings["Shop:PageSize"];
            if (pageSizeText != null)
            {
                if (!int.TryParse(pageSizeText, out pageSize) || pageSize < 1 || pageSize > 100)
                {
                    throw new ConfigurationErrorsException(
                        "appSettings key 'Shop:PageSize' must be a whole number from 1 to 100.");
                }
            }

            var maintenance = false;
            var maintenanceText = appSettings["Shop:Maintenance"];
            if (maintenanceText != null && !bool.TryParse(maintenanceText, out maintenance))
            {
                throw new ConfigurationErrorsException("appSettings key 'Shop:Maintenance' must be true or false.");
            }

            var connection = connectionStrings["Shop"];
            if (connection == null || string.IsNullOrWhiteSpace(connection.ConnectionString))
            {
                throw new ConfigurationErrorsException("Connection string 'Shop' is missing.");
            }

            return new ShopSettings(storeName, pageSize, maintenance, connection.ConnectionString);
        }
    }
}
