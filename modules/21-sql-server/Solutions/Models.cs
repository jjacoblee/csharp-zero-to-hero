namespace M21.SqlServer.Solutions;

// The shapes the queries return. Plain records: no database knowledge in them.

/// <summary>One row of dbo.Products. DiscontinuedAt is NULL in the database for products on sale.</summary>
public record Product(int Id, string Name, string Category, decimal Price, int Stock, DateTime? DiscontinuedAt);

/// <summary>A product that is not in the database yet, so it has no Id.</summary>
public record NewProduct(string Name, string Category, decimal Price, int Stock);

/// <summary>A customer with the number of orders and the money spent.</summary>
public record CustomerTotal(string Name, int Orders, decimal Total);

/// <summary>Numbers about the products on sale in one category.</summary>
public record CategoryStats(string Category, int Products, decimal AveragePrice, int TotalStock);
