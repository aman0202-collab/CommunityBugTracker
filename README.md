# Community Bug/Issue Tracker

| Folder | What it is |
| --- | --- |
| `Database` | SQL Server script (tables, stored procedure, starting categories) |
| `BugTracker.Web` | Main app: C#, ASP.NET Core (.NET 10), MVC, ADO.NET |
| `BugTracker.Admin` | Admin module: ASP.NET Web Forms (.NET Framework 4.8), ADO.NET |

## What you need (Windows)

- Visual Studio 2026 Community with the **ASP.NET and web development** workload,
  including the .NET Framework 4.8 tools
- SQL Server Express or LocalDB
- Internet on the first build (downloads the `Microsoft.Data.SqlClient` package)

## Run it

1. **Create the database.** Open `Database/IssueTrackerDb.sql` in SQL Server
   Management Studio (or Visual Studio), connect to `(localdb)\MSSQLLocalDB`
   and execute it.
2. **Check the connection string** in `BugTracker.Web/appsettings.json` and
   `BugTracker.Admin/Web.config`. For SQL Server Express use `.\SQLEXPRESS`
   as the server name (write it as `.\\SQLEXPRESS` inside the JSON file).
3. **Main app:** open `BugTracker.Web/BugTracker.Web.csproj` and press F5.
   It opens at http://localhost:5080
4. **Make yourself administrator:** register in the app, run the commented
   `UPDATE` statement at the end of the SQL script with your email, then log
   out and log in again.
5. **Admin module:** in Visual Studio choose File > Open > Web Site, select the
   `BugTracker.Admin` folder, set `Default.aspx` as the start page and press F5.
   It only accepts requests from the same computer.

## Common problems

| Message | Fix |
| --- | --- |
| "A network-related or instance-specific error" | SQL Server is not running or the server name in the connection string is wrong |
| "Cannot open database IssueTrackerDb" | Run the SQL script first, on the same server as in the connection string |
| ".NET 10 is not supported" | Update to Visual Studio 2026 |
| No "Administrator" box on an issue | Log out and log in again after running the `UPDATE` |

## Testing status

The code was tested on Linux with stand-ins: SQLite in place of SQL Server, and
Mono for Web Forms. It has **not** yet been run on Windows with SQL Server, and
the real `Microsoft.Data.SqlClient` package was not available during testing.
Go through every page once on your computer before submitting.

## Files to read before a viva

1. `BugTracker.Web/Program.cs` - startup, dependency injection, login setup
2. `BugTracker.Web/Controllers/IssuesController.cs` - MVC and permissions
3. `BugTracker.Web/Data/IssueRepository.cs` - ADO.NET, parameters, transactions
4. `BugTracker.Admin/App_Code/Db.cs` - DataAdapter and DataSet
5. `BugTracker.Admin/Categories.aspx.cs` - Web Forms events and postback
