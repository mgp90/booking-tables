using BookingTables.Domain;
using Microsoft.EntityFrameworkCore;

namespace BookingTables.Tests;

public class BookingServiceTests : IDisposable
{
    private readonly TestShop shop = new();
    private static readonly DateOnly Tuesday = TestShop.Monday.AddDays(1);

    public void Dispose() => shop.Dispose();

    [Fact]
    public async Task Books_the_smallest_table_that_fits()
    {
        var big = shop.AddTable(TableType.LowId, capacity: 8, name: "Big");
        var small = shop.AddTable(TableType.LowId, capacity: 4, name: "Small");
        shop.AddTable(TableType.HighId, capacity: 2, name: "High");
        var game = shop.AddGame(TableType.LowId, maxPlayers: 8);
        var guest = shop.AddGuest();

        var two = await shop.Book(guest, game, Tuesday, 12, players: 2);
        var six = await shop.Book(guest, game, Tuesday, 15, players: 6);

        Assert.True(two.Succeeded, two.Error);
        Assert.Equal(small.Id, two.Booking!.GamingTableId);
        Assert.Equal(new TimeOnly(13, 0), two.Booking.EndTime);
        Assert.True(six.Succeeded, six.Error);
        Assert.Equal(big.Id, six.Booking!.GamingTableId);
    }

    [Fact]
    public async Task Players_are_the_guest_first_then_the_names_given()
    {
        shop.AddTable(TableType.LowId, capacity: 4);
        var game = shop.AddGame(TableType.LowId);
        var guest = shop.AddGuest(profileName: "Ana");

        var result = await shop.Book(guest, game, Tuesday, 12, players: 3, others: [" Luis ", "Marta"]);

        Assert.True(result.Succeeded, result.Error);
        using var db = shop.NewDb();
        var saved = await db.Bookings.Include(b => b.PlayerNames).SingleAsync();
        Assert.Equal(["Ana", "Luis", "Marta"], saved.PlayerNames.OrderBy(p => p.Position).Select(p => p.Name));
    }

    [Fact]
    public async Task Booking_needs_a_profile_name_and_a_name_for_every_other_player()
    {
        shop.AddTable(TableType.LowId, capacity: 4);
        var game = shop.AddGame(TableType.LowId);
        var nameless = shop.AddGuest("nameless", profileName: null);
        var guest = shop.AddGuest();

        Assert.False((await shop.Book(nameless, game, Tuesday, 12, players: 2)).Succeeded);
        Assert.False((await shop.Book(guest, game, Tuesday, 12, players: 3, others: ["Luis"])).Succeeded);
        Assert.False((await shop.Book(guest, game, Tuesday, 12, players: 2, others: ["  "])).Succeeded);
        Assert.False((await shop.Book(guest, game, Tuesday, 12, players: 2, others: [new string('x', Booking.MaxNameLength + 1)])).Succeeded);
        Assert.True((await shop.Book(guest, game, Tuesday, 12, players: 1, others: [])).Succeeded);
    }

    [Fact]
    public async Task Changing_a_booking_updates_its_player_names()
    {
        shop.AddTable(TableType.LowId, capacity: 4);
        var game = shop.AddGame(TableType.LowId);
        var guest = shop.AddGuest(profileName: "Ana");
        var first = await shop.Book(guest, game, Tuesday, 12, players: 3, others: ["Luis", "Marta"]);

        var changed = await shop.Book(guest, game, Tuesday, 14, players: 2, others: ["Pablo"], changing: first.Booking!.Id);

        Assert.True(changed.Succeeded, changed.Error);
        using var db = shop.NewDb();
        Assert.Equal(["Ana", "Pablo"], (await db.BookingPlayers.OrderBy(p => p.Position).ToListAsync()).Select(p => p.Name));
    }

    [Fact]
    public async Task Same_table_cannot_be_booked_twice_at_overlapping_times()
    {
        shop.AddTable(TableType.HighId);
        var game = shop.AddGame(TableType.HighId, minutes: 60);
        var a = shop.AddGuest("a");
        var b = shop.AddGuest("b");

        Assert.True((await shop.Book(a, game, Tuesday, 12)).Succeeded);
        Assert.False((await shop.Book(b, game, Tuesday, 12, 30)).Succeeded);
        Assert.True((await shop.Book(b, game, Tuesday, 13)).Succeeded); // starts exactly when the first ends
    }

    [Fact]
    public async Task Other_table_type_is_never_used()
    {
        shop.AddTable(TableType.HighId);
        var lowGame = shop.AddGame(TableType.LowId);

        var result = await shop.Book(shop.AddGuest(), lowGame, Tuesday, 12);

        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task Cannot_book_across_a_closing_break()
    {
        shop.AddTable(TableType.LowId);
        var game = shop.AddGame(TableType.LowId, minutes: 120);
        shop.Change(db => db.ClosingBreaks.Add(new ClosingBreak { StartTime = new(14, 0), EndTime = new(16, 0) }));
        var guest = shop.AddGuest();

        Assert.False((await shop.Book(guest, game, Tuesday, 13)).Succeeded);
        Assert.True((await shop.Book(guest, game, Tuesday, 12)).Succeeded);
    }

    [Fact]
    public async Task Cannot_book_on_a_closed_special_day()
    {
        shop.AddTable(TableType.LowId);
        var game = shop.AddGame(TableType.LowId);
        shop.Change(db => db.SpecialDays.Add(new SpecialDay { Date = Tuesday, IsOpen = false }));

        Assert.False((await shop.Book(shop.AddGuest(), game, Tuesday, 12)).Succeeded);
    }

    [Fact]
    public async Task Respects_notice_and_how_far_ahead()
    {
        shop.AddTable(TableType.LowId);
        var game = shop.AddGame(TableType.LowId);
        var guest = shop.AddGuest();
        // Clock is Monday 08:00; defaults: 1 hour notice, 30 days ahead.

        Assert.False((await shop.Book(guest, game, TestShop.Monday, 8, 30)).Succeeded);
        Assert.True((await shop.Book(guest, game, TestShop.Monday, 10)).Succeeded);
        Assert.False((await shop.Book(guest, game, TestShop.Monday.AddDays(31), 12)).Succeeded);
    }

    [Fact]
    public async Task Players_must_be_within_game_limits()
    {
        shop.AddTable(TableType.LowId, capacity: 8);
        var game = shop.AddGame(TableType.LowId, minPlayers: 3, maxPlayers: 5);
        var guest = shop.AddGuest();

        Assert.False((await shop.Book(guest, game, Tuesday, 12, players: 2)).Succeeded);
        Assert.False((await shop.Book(guest, game, Tuesday, 12, players: 6)).Succeeded);
        Assert.True((await shop.Book(guest, game, Tuesday, 12, players: 4)).Succeeded);
    }

    [Fact]
    public async Task Guest_is_limited_to_max_upcoming_bookings()
    {
        shop.AddTable(TableType.LowId);
        var game = shop.AddGame(TableType.LowId);
        shop.Change(db => db.BookingSettings.Single().MaxActiveBookingsPerGuest = 2);
        var guest = shop.AddGuest();

        Assert.True((await shop.Book(guest, game, Tuesday, 10)).Succeeded);
        Assert.True((await shop.Book(guest, game, Tuesday, 12)).Succeeded);
        Assert.False((await shop.Book(guest, game, Tuesday, 14)).Succeeded);
    }

    [Fact]
    public async Task Cancel_is_refused_inside_the_cutoff()
    {
        shop.AddTable(TableType.LowId);
        var game = shop.AddGame(TableType.LowId);
        var guest = shop.AddGuest();
        var soon = (await shop.Book(guest, game, TestShop.Monday, 10)).Booking!; // 2 h away, cutoff is 2 h
        var later = (await shop.Book(guest, game, Tuesday, 10)).Booking!;

        shop.Clock.Advance(TimeSpan.FromMinutes(1));

        Assert.False((await shop.Service.CancelAsync(guest, soon.Id)).Succeeded);
        Assert.True((await shop.Service.CancelAsync(guest, later.Id)).Succeeded);
        await using var db = shop.NewDb();
        Assert.Equal(BookingStatus.CancelledByGuest, (await db.Bookings.SingleAsync(b => b.Id == later.Id)).Status);
    }

    [Fact]
    public async Task Guest_cannot_cancel_someone_elses_booking()
    {
        shop.AddTable(TableType.LowId);
        var game = shop.AddGame(TableType.LowId);
        var booking = (await shop.Book(shop.AddGuest("owner"), game, Tuesday, 10)).Booking!;

        Assert.False((await shop.Service.CancelAsync(shop.AddGuest("other"), booking.Id)).Succeeded);
    }

    [Fact]
    public async Task Changing_a_booking_can_overlap_its_own_old_time()
    {
        var table = shop.AddTable(TableType.LowId);
        var game = shop.AddGame(TableType.LowId);
        var guest = shop.AddGuest();
        var booking = (await shop.Book(guest, game, Tuesday, 12)).Booking!;

        var moved = await shop.Book(guest, game, Tuesday, 12, 30, changing: booking.Id);

        Assert.True(moved.Succeeded, moved.Error);
        Assert.Equal(booking.Id, moved.Booking!.Id);
        await using var db = shop.NewDb();
        var stored = await db.Bookings.SingleAsync();
        Assert.Equal(new TimeOnly(12, 30), stored.StartTime);
        Assert.Equal(table.Id, stored.GamingTableId);
    }

    [Fact]
    public async Task Hidden_table_type_cannot_be_booked()
    {
        shop.AddTable(TableType.LowId);
        var game = shop.AddGame(TableType.LowId);
        var guest = shop.AddGuest();
        shop.Change(db => db.TableTypes.Single(t => t.Id == TableType.LowId).IsActive = false);

        Assert.False((await shop.Book(guest, game, Tuesday, 12)).Succeeded);

        shop.Change(db => db.TableTypes.Single(t => t.Id == TableType.LowId).IsActive = true);
        Assert.True((await shop.Book(guest, game, Tuesday, 12)).Succeeded);
    }

    [Fact]
    public async Task New_table_type_works_like_the_built_in_ones()
    {
        var type = new TableType { Name = "Big round", Description = "seated, 8" };
        shop.Change(db => db.TableTypes.Add(type));
        var table = shop.AddTable(type.Id, capacity: 8);
        shop.AddTable(TableType.LowId, capacity: 8);
        var game = shop.AddGame(type.Id, maxPlayers: 8);

        var result = await shop.Book(shop.AddGuest(), game, Tuesday, 12, players: 6);

        Assert.True(result.Succeeded, result.Error);
        Assert.Equal(table.Id, result.Booking!.GamingTableId);
    }

    [Fact]
    public void A_table_type_in_use_cannot_be_deleted()
    {
        shop.AddTable(TableType.HighId);

        Assert.Throws<DbUpdateException>(() =>
            shop.Change(db => db.TableTypes.Remove(db.TableTypes.Single(t => t.Id == TableType.HighId))));
    }

    [Theory]
    [InlineData("High 1", "High 2")]
    [InlineData("High 9", "High 10")]
    [InlineData("Window", "Window 2")]
    [InlineData("T1", "T3")] // T2 is taken
    public void Duplicate_gets_the_next_free_name(string original, string expected)
    {
        var taken = new HashSet<string>(["High 1", "High 9", "Window", "T1", "T2"], StringComparer.OrdinalIgnoreCase);

        Assert.Equal(expected, BookingTables.Components.Pages.Admin.Tables.NextFreeName(original, taken));
    }

    [Fact]
    public async Task Slots_show_when_every_table_is_taken()
    {
        shop.AddTable(TableType.HighId);
        var game = shop.AddGame(TableType.HighId, minutes: 60);
        await shop.Book(shop.AddGuest(), game, Tuesday, 12);

        var slots = await shop.Service.GetSlotsAsync(game.Id, Tuesday, players: 2);

        Assert.Equal("Fully booked", slots.Single(s => s.Start == new TimeOnly(12, 0)).UnavailableReason);
        Assert.Equal("Fully booked", slots.Single(s => s.Start == new TimeOnly(11, 30)).UnavailableReason);
        Assert.True(slots.Single(s => s.Start == new TimeOnly(13, 0)).IsAvailable);
        Assert.Equal(new TimeOnly(21, 0), slots.Last().Start);
    }
}
