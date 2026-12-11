from lib import *


class S10E1(Sol):
    title = "10 · Solution 1 · OnModelCreating"
    goal = "What each line changes in the database schema"
    module, anchor = "10", "OnModelCreating("
    steps = [
        ("Entity<Customer>", "EF Core already guessed tables and keys from the classes. This method adds what it cannot guess.", "table Customers (by convention)"),
        ("IsRequired().HasMaxLength(100)", "Name: NOT NULL and at most 100 characters.", "Name   TEXT(100) NOT NULL"),
        ("HasMaxLength(200)", "Email: at most 200 characters.", "Email  TEXT(200)"),
        ("IsUnique", "A unique index: the DATABASE refuses a second customer with the same email.", "UNIQUE INDEX on Email"),
        ("IsConcurrencyToken", "Version becomes a concurrency token: every UPDATE also checks that Version is unchanged.", "UPDATE ... WHERE Id = @id AND Version = @old"),
    ]
    why = [
        "Rules in the model end up in the database itself, so they hold for every program that writes to it, not only for this code.",
        "A uniqueness check done in C# (\"look first, then insert\") has a gap between the two steps. Only an index closes it.",
        "The fluent API keeps the entity classes plain. Attributes on the properties would also work; teams pick one style.",
    ]


class S10E2(Sol):
    title = "10 · Solution 2 · GetCustomerSummariesAsync"
    goal = "Traced with Ada (2 orders) and Bob (no orders)"
    module, anchor = "10", "GetCustomerSummariesAsync("
    steps = [
        ("db.Customers", "Start from Customers, not Orders. That is why customers WITHOUT orders are included.", "nothing sent to the database yet"),
        ("OrderBy", "Still only describing the query.", "ORDER BY Name"),
        ("Select(c => new CustomerSummary", "Project: say exactly which values are wanted. Only these are fetched.", "SELECT Name, ..."),
        ("c.Orders.Count", "Using the navigation inside the query becomes a COUNT in SQL.", "(SELECT COUNT(*) FROM Orders ...)"),
        ("SelectMany", "All lines of all orders, quantity times price, summed. Also done by the database.", "(SELECT SUM(Quantity * UnitPriceCents) ...)"),
        ("ToListAsync", "NOW one SQL statement is sent, and the rows come back as summaries.", "Ada  2  4200\nBob  0     0"),
    ]
    why = [
        "One round trip, whatever the number of customers. Loading customers and then looping over `customer.Orders` would send one extra query per customer: the N+1 problem.",
        "A projection to a small record fetches three columns instead of whole entities, and nothing is change-tracked.",
        "The sum over no rows is 0 because the target type is a non-nullable `int`.",
    ]


class S10E3(Sol):
    title = "10 · Solution 3 · GetOrderDetailsAsync"
    goal = "Traced with orderId = 5 (two lines)"
    module, anchor = "10", "GetOrderDetailsAsync("
    steps = [
        ("db.Orders", "Start describing a query on Orders.", ""),
        ("AsNoTracking", "For display only: tell EF Core not to remember these objects for change detection.", "tracking: off (faster, less memory)"),
        ("Include(o => o.Lines)", "Related data is NOT loaded unless asked for. Include asks for the lines...", "Order + Lines"),
        ("ThenInclude", "...and ThenInclude goes one level deeper: each line's product.", "Order + Lines + Product"),
        ("SingleOrDefaultAsync", "Execute. Exactly one match gives the order; none gives null.", "Order 5\n  2 x Keyboard\n  1 x Mouse"),
    ]
    why = [
        "Without `Include`, `order.Lines` would simply be empty. EF Core does not load related data behind your back unless lazy loading is switched on, and it usually should not be.",
        "`AsNoTracking` is the right default for read-only requests. Tracking is only needed when you intend to change and save.",
        "`SingleOrDefault` states that an id matches at most one row; `FirstOrDefault` would hide a duplicate.",
    ]


class S10E4(Sol):
    title = "10 · Solution 4 · ApplyCategoryDiscountAsync"
    goal = 'Traced with category = "books", percent = 10, three matching products'
    module, anchor = "10", "ApplyCategoryDiscountAsync("
    steps = [
        ("Where", "Describe WHICH rows.", "WHERE Category = 'books'"),
        ("ExecuteUpdateAsync", "ExecuteUpdate turns the whole thing into ONE UPDATE statement. No product is loaded into memory.", "UPDATE Products SET ..."),
        ("SetProperty", "The new value is computed by the database from the old one, in whole cents.", "PriceCents = PriceCents * 90 / 100\n1000 -> 900"),
        ("return await", "The result is the number of rows the database changed.", "returns 3"),
    ]
    why = [
        "The load-change-save way would fetch every product, change it in C#, and send one UPDATE per row. For ten thousand products that is ten thousand statements instead of one.",
        "`ExecuteUpdate` runs immediately and bypasses the change tracker. Entities already loaded in this context still show the old price, so do not mix the two styles in one unit of work.",
    ]


class S10E5(Sol):
    title = "10 · Solution 5 · TryRenameAsync"
    goal = "Traced when someone else changed the product after we loaded it"
    module, anchor = "10", "TryRenameAsync("
    steps = [
        ("product.Name = newName", "We loaded the product at Version 1. Meanwhile another user saved it: the database now has Version 2.", "ours: Version 1\ndatabase: Version 2"),
        ("product.Version++", "Make our change and bump the version.", "ours: Version 2 (was 1)"),
        ("SaveChangesAsync", "EF Core sends: UPDATE ... WHERE Id = 7 AND Version = 1. No row has Version 1 any more.", "rows affected: 0"),
        ("catch (DbUpdateConcurrencyException)", "Zero rows where one was expected: EF Core throws. Our change was NOT written.", "conflict detected"),
        ("ReloadAsync", "Refresh our object with what is really in the database, so the caller can show it.", "ours: the other user's values, Version 2"),
        ("return false", "Report the conflict instead of overwriting the other user's work.", "returns false"),
    ]
    why = [
        "Without the token the second save silently wins and the first user's change disappears: a lost update.",
        "Nothing is locked while the user is thinking. The check happens only at the moment of saving, which is why it is called *optimistic*.",
        "On SQL Server you would normally use a `rowversion` column that the database bumps itself. SQLite has none, so this course bumps an integer by hand.",
    ]


class S10E6(Sol):
    title = "10 · Solution 6 · GetProductPageAsync"
    goal = "Traced with page = 2, pageSize = 10, 25 products"
    module, anchor = "10", "GetProductPageAsync("
    steps = [
        ("CountAsync", "First query: how many products are there in total? Needed to show 'page 2 of 3'.", "total = 25"),
        ("AsNoTracking", "Second query, read-only.", ""),
        ("OrderBy", "Paging REQUIRES a fixed order. Without it the database may return rows in any order.", "ORDER BY Name"),
        ("Skip", "Skip the pages before this one.", "(2 - 1) * 10 = skip 10"),
        ("Take", "Take one page.", "take 10  -> rows 11 to 20"),
        ("ToListAsync", "Execute: only ten rows travel from the database.", "items = 10 products"),
        ("return (items, total)", "Return both values as a tuple.", "(10 items, 25)"),
    ]
    why = [
        "Skip and Take are translated to SQL (`LIMIT`/`OFFSET`). Calling `ToList()` first and paging in memory would transfer the whole table.",
        "Without `OrderBy`, the same product can appear on two pages or on none.",
        "Offset paging gets slow for very deep pages; large data sets page by key instead (\"give me ten after name X\").",
    ]
