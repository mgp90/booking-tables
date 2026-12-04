using BookingTables.Data;
using BookingTables.Domain;
using BookingTables.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;

namespace BookingTables.Tests;

/// <summary>
/// A shop backed by an in-memory SQLite database, with the seeded defaults
/// (open 10:00–22:00 every day) and a clock fixed at Monday 1 March 2027, 08:00.
/// </summary>
public sealed class TestShop : IDisposable
{
    public static readonly DateOnly Monday = new(2027, 3, 1);

    private readonly SqliteConnection connection;
    private readonly DbContextOptions<ApplicationDbContext> options;

    public FakeTimeProvider Clock { get; }
    public BookingService Service { get; }

    public TestShop()
    {
        connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(connection).Options;
        using (var db = NewDb()) db.Database.EnsureCreated();

        Clock = new FakeTimeProvider(new DateTimeOffset(Monday.ToDateTime(new TimeOnly(8, 0)), TimeSpan.Zero));
        Clock.SetLocalTimeZone(TimeZoneInfo.Utc);
        Service = new BookingService(new Factory(this), Clock);
    }

    public ApplicationDbContext NewDb() => new(options);

    public string AddGuest(string name = "guest", string? profileName = "Guest Name")
    {
        using var db = NewDb();
        var user = new ApplicationUser { UserName = $"{name}@test", Email = $"{name}@test", Name = profileName };
        db.Users.Add(user);
        db.SaveChanges();
        return user.Id;
    }

    public GamingTable AddTable(int tableTypeId, int capacity = 4, string? name = null)
    {
        using var db = NewDb();
        var table = new GamingTable { Name = name ?? $"Table {Guid.NewGuid():N}"[..12], TableTypeId = tableTypeId, Capacity = capacity };
        db.GamingTables.Add(table);
        db.SaveChanges();
        return table;
    }

    public Game AddGame(int tableTypeId, int minutes = 60, int minPlayers = 1, int maxPlayers = 4)
    {
        using var db = NewDb();
        var game = new Game { Name = $"Game {Guid.NewGuid():N}", TableTypeId = tableTypeId, DurationMinutes = minutes, MinPlayers = minPlayers, MaxPlayers = maxPlayers };
        db.Games.Add(game);
        db.SaveChanges();
        return game;
    }

    public void Change(Action<ApplicationDbContext> change)
    {
        using var db = NewDb();
        change(db);
        db.SaveChanges();
    }

    /// <summary>Books with made-up names for the other players ("Player 2", "Player 3"…) unless <paramref name="others"/> are given.</summary>
    public Task<BookingResult> Book(string user, Game game, DateOnly date, int hour, int minute = 0, int players = 2, int? changing = null, string[]? others = null) =>
        Service.BookAsync(new BookingRequest(user, game.Id, date, new TimeOnly(hour, minute), players,
            others ?? Enumerable.Range(2, Math.Max(0, players - 1)).Select(n => $"Player {n}").ToArray(), null), changing);

    public void Dispose() => connection.Dispose();

    private sealed class Factory(TestShop shop) : IDbContextFactory<ApplicationDbContext>
    {
        public ApplicationDbContext CreateDbContext() => shop.NewDb();
    }
}
