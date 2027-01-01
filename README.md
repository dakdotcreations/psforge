# psforge

## DotForge
Offline Windows x64 workshop costing prototype. .NET 10 MAUI Blazor Hybrid, SQLite and ClosedXML. Requires WebView2 Runtime. No client data or default accounts.

## First run
Extract the entire Windows Actions artifact before launching DotForge.exe. Register an administrator (10+ character password), sign in and open Company. Set business details. Use Users to create operators or read-only viewers. Add rates, clients and employees. Dimensions are metres, money is whole UGX. Create a draft under Projects, enter costs and add work. Assign exact shares for each service. Approve and start work before completing services. Employees earn each service on completion. Advances and deductions reduce balances. Print reports with Microsoft Print to PDF. Excel writes to Documents.

## Development
Run dotnet run --project Checks -c Release. On Windows with .NET 10 and Windows tooling run dotnet workload install maui-windows then dotnet publish WindowsHost/DotForge.csproj -c Release -r win-x64 --self-contained true -o dist. The workflow runs Playwright against the Release app on a clean Windows runner. The WebView2 test port is enabled only by the runner. Check first launch, restart persistence, Excel and printing on Windows before deployment.

## Assumptions and limits
First matching band within the chosen family. Class follows both dimension bounds. Use Revise to replace a locked rate. Existing draft items keep their original band while measurements fit. Each item saves the original band. Margin is gross profit as a percentage of price. Overhead is a project amount. Customer quotations show scope and a single total. Branding supports logos and three document styles. Accounts share a Windows profile. UI roles are for trusted local use only. SQLite is unencrypted. No email password recovery, payment reversals, automatic backups or network sync. Test with sample data. UUIDs and revision checks support later migration from one JSON workspace to per-record storage.

## Upgrading from the prototype
Close the previous version. Extract into a separate folder and launch under the same Windows profile. Keep the same application ID and assembly name. On first save, SQLite takes a snapshot in the before_blazor table within the existing database. Keep an independent copy of forge.db before upgrading. Do not edit the same workspace in the older application after migration.

Existing users sign in with their usernames. Add emails through Users. Employee numbers are generated for existing records. A project expense is an explicit cash entry, separate from quoting estimates, client receipts and employee ledger transactions. Staff pay does not automatically create a project expense.

## Architecture
WindowsHost provides a native MAUI title bar, BlazorWebView, SQLite, Excel, camera and print adapters. Shared is a Razor class library with no MAUI dependency. A new host registers IPlatformService and supplies the CSS and JavaScript helpers from the host web root. Only metal works is enabled. Each item retains its own type so future forms can share a project.
