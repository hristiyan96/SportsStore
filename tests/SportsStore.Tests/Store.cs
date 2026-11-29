using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SportsStore.Core.Entities;
using SportsStore.Data;

namespace SportsStore.Tests;

internal static class Store
{
    public static ApplicationDbContext InMemory()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var db = new ApplicationDbContext(options);
        db.Database.EnsureCreated();
        return db;
    }

    public static SqliteStore Sqlite()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection)
            .Options;

        var db = new ApplicationDbContext(options);
        db.Database.EnsureCreated();
        return new SqliteStore(db, connection);
    }

    public static Product Product(int id, string name, int stock = 5, bool active = true, int categoryId = 1, int brandId = 1, string? sku = null, decimal price = 10m)
    {
        return new Product
        {
            Id = id,
            Name = name,
            Description = name + " description",
            Sku = sku ?? "SKU-" + id,
            Price = price,
            StockQuantity = stock,
            IsActive = active,
            CategoryId = categoryId,
            BrandId = brandId,
            SupplierId = 1,
            CreatedOn = DateTime.UtcNow
        };
    }
}

internal sealed class SqliteStore : IDisposable
{
    public SqliteStore(ApplicationDbContext db, SqliteConnection connection)
    {
        Db = db;
        Connection = connection;
    }

    public ApplicationDbContext Db { get; }

    public SqliteConnection Connection { get; }

    public void Dispose()
    {
        Db.Dispose();
        Connection.Dispose();
    }
}
