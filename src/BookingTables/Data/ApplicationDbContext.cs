using BookingTables.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace BookingTables.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<TableType> TableTypes => Set<TableType>();
    public DbSet<GamingTable> GamingTables => Set<GamingTable>();
    public DbSet<Game> Games => Set<Game>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<BookingPlayer> BookingPlayers => Set<BookingPlayer>();
    public DbSet<WeeklyOpeningHours> WeeklyOpeningHours => Set<WeeklyOpeningHours>();
    public DbSet<ClosingBreak> ClosingBreaks => Set<ClosingBreak>();
    public DbSet<SpecialDay> SpecialDays => Set<SpecialDay>();
    public DbSet<BookingSettings> BookingSettings => Set<BookingSettings>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<WeeklyOpeningHours>(e =>
        {
            e.Property(x => x.DayOfWeek).ValueGeneratedNever();
            e.HasData(Enum.GetValues<DayOfWeek>().Select(d => new WeeklyOpeningHours
            {
                DayOfWeek = d,
                IsOpen = true,
                OpenTime = new TimeOnly(10, 0),
                CloseTime = new TimeOnly(22, 0),
            }));
        });

        builder.Entity<TableType>(e =>
        {
            e.HasIndex(x => x.Name).IsUnique();
            e.HasData(
                new TableType { Id = TableType.HighId, Name = "High", Description = "standing" },
                new TableType { Id = TableType.LowId, Name = "Low", Description = "seated" });
        });

        // A type can only be removed once no table or game uses it.
        builder.Entity<GamingTable>().HasOne(x => x.TableType).WithMany(t => t.Tables).HasForeignKey(x => x.TableTypeId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Game>().HasOne(x => x.TableType).WithMany(t => t.Games).HasForeignKey(x => x.TableTypeId).OnDelete(DeleteBehavior.Restrict);

        builder.Entity<SpecialDay>().HasIndex(x => x.Date).IsUnique();

        builder.Entity<BookingSettings>(e =>
        {
            e.Property(x => x.Id).ValueGeneratedNever();
            e.HasData(new BookingSettings());
        });

        builder.Entity<BookingPlayer>().HasIndex(p => new { p.BookingId, p.Position }).IsUnique();

        builder.Entity<Booking>(e =>
        {
            // Bookings are history: deleting a table, game or user must not silently delete them.
            e.HasOne(x => x.GamingTable).WithMany(t => t.Bookings).HasForeignKey(x => x.GamingTableId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.PlayerNames).WithOne().HasForeignKey(p => p.BookingId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Game).WithMany().HasForeignKey(x => x.GameId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);

            // The availability check looks up a table's bookings for a date; the guest view looks up a user's.
            e.HasIndex(x => new { x.GamingTableId, x.Date });
            e.HasIndex(x => new { x.UserId, x.Date });
        });

        builder.Entity<IdentityRole>().HasData(new IdentityRole
        {
            Id = Data.Roles.AdminRoleId,
            Name = Data.Roles.Admin,
            NormalizedName = Data.Roles.Admin.ToUpperInvariant(),
            ConcurrencyStamp = Data.Roles.AdminRoleId,
        });
    }
}
