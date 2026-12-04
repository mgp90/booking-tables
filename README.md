# Booking Tables

A web app for a gaming shop with a small number of tables. Guests book a table for a game, a day and a time; the shop's admin decides which tables, games and opening hours there are.

Built with .NET 10 and Blazor, using SQLite for the data and ASP.NET Core Identity for accounts.

## What it does

**Guests**

- Pick a game, a day and a start time; the app finds a free table of the right type and size.
- See, change or cancel their bookings (up to a set time before the start).
- Use the app in English or Spanish, and choose a theme: Automatic, Light, Dark, Forest, Ocean or Sunset.

**Admin**

- **Tables**: add, edit, duplicate or deactivate tables, each with a type and a number of seats.
- **Table types**: add, rename, hide or remove the kinds of table (for example high tables to stand at and low tables to sit at).
- **Games**: say which table type each game needs, how long it lasts and how many players it takes.
- **Opening hours**: weekly hours, a mid-day break, and days the shop is closed or opens differently.
- **Booking rules**: how far ahead guests can book, how much notice is needed, how late they can cancel, and how many bookings each guest can hold.
- **Bookings**: see every booking for a day and cancel when needed.

## Run it on your computer

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

1. Get the code:

   ```powershell
   git clone https://github.com/mgp90/booking-tables.git
   cd booking-tables
   ```

2. Choose the admin account's email and password. They are kept in .NET user secrets on your computer, never in the code:

   ```powershell
   dotnet user-secrets set "Admin:Email" "admin@example.com" --project src/BookingTables
   dotnet user-secrets set "Admin:Password" "<your password>" --project src/BookingTables
   ```

   The password needs at least 6 characters, with an upper case letter, a lower case letter, a number and a symbol.

3. Start the app:

   ```powershell
   dotnet run --project src/BookingTables
   ```

4. Open http://localhost:5015 and log in with the admin email and password.

On first start the app creates its database (`src/BookingTables/Data/app.db`) and the admin account. Then set up your tables, games and opening hours from the Admin menu.

Guests create their own accounts with **Register**. The app doesn't send emails yet, so after registering it shows a link to confirm the account.

## Run the tests

```powershell
dotnet test
```

The tests cover the booking rules (free tables, opening hours, limits), table types, and that every text in the app has a Spanish translation.

## Project layout

| Folder | What's in it |
| --- | --- |
| `src/BookingTables/Components/Pages/Guest` | Booking and My bookings pages |
| `src/BookingTables/Components/Pages/Admin` | Admin pages |
| `src/BookingTables/Components/Account` | Log in, register and account pages |
| `src/BookingTables/Domain` | Tables, games, bookings, opening hours and rules |
| `src/BookingTables/Services/BookingService.cs` | The booking rules: free start times, booking, changing and cancelling |
| `src/BookingTables/Data` | Database context and migrations |
| `src/BookingTables/Resources` | Spanish translations |
| `tests/BookingTables.Tests` | Tests |

## Adding or changing text

Texts are written in English in the pages, inside `T("...")`. The Spanish version goes in `src/BookingTables/Resources/SharedResource.es.resx`, with the English text as the name. If a translation is missing, the page shows the English text, and `dotnet test` lists what is missing.

## Changing the database

After changing the classes in `Domain`, add a migration. The app applies it on its next start:

```powershell
dotnet tool restore
dotnet ef migrations add <Name> --project src/BookingTables
```
