# psforge

## DotForge
Offline Windows x64 workshop costing prototype. .NET 10 MAUI Blazor Hybrid, SQLite and ClosedXML. Requires WebView2 Runtime. No client data or default accounts.

## First run
Extract the entire Windows Actions artifact before launching DotForge.exe. Register an administrator (10+ character password), sign in and open Company. Set business details and create operators or read-only viewers. Add rates, clients and employees. Dimensions are metres, money is whole UGX. Create a draft under Projects, enter costs and add work. Assign exact shares for each service. Approve and start work before completing services. Employees earn each service on completion. Advances and deductions reduce balances. Print reports with Microsoft Print to PDF. Excel writes to Documents.

## Development
Run dotnet run --project Checks -c Release. The last test uses a simulated DOM and storage bridge. On Windows with .NET 10 and Windows tooling run dotnet workload install maui-windows then dotnet publish WindowsHost/DotForge.csproj -c Release -r win-x64 --self-contained true -o dist. The workflow checks Blazor first render. Check first launch, restart persistence, Excel and printing on Windows before deployment.

## Assumptions and limits
First matching band within the chosen family. Manual selection still enforces both dimension bounds. Update a rate by reusing its unique code. Each item saves the original band. Margin is gross profit as a percentage of price. Overhead is a project amount. Customer quotations show scope and a single total. Branding supports logos and three document styles. Accounts share a Windows profile. UI roles are for trusted local use only. SQLite is unencrypted. No email password recovery, payment reversals, automatic backups or network sync. Test with sample data. UUIDs and revision checks support later migration from one JSON workspace to per-record storage.
