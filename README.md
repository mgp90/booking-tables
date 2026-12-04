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
