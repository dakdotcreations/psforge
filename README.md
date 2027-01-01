# psforge

## DotForge
Offline Windows x64 workshop costing prototype. .NET 10 MAUI Blazor Hybrid, SQLite and ClosedXML. Requires WebView2 Runtime. No client data or default accounts.

## First run
Extract the entire Windows Actions artifact before launching DotForge.exe. Register an administrator (10+ character password), sign in and open Company. Set business details. Use Users to create operators or read-only viewers. Add rates, clients and employees. Dimensions are metres, money is whole UGX. Create a draft under Projects, enter costs and add work. Assign exact shares for each service. Approve and start work before completing services. Employees earn each service on completion. Advances and deductions reduce balances. Print reports with Microsoft Print to PDF. Excel writes to Documents.

## Development
Run dotnet run --project Checks -c Release. On Windows with .NET 10 and Windows tooling run dotnet workload install maui-windows then dotnet publish NativeHost/DotForge.csproj -c Release -r win-x64 --self-contained true -o dist. The workflow tests the shared interface in a disposable Blazor host in Edge and checks the first native render separately. Check first launch, restart persistence, Excel and printing on Windows before deployment.

## Assumptions and limits
First matching band within the chosen family. Class follows both dimension bounds. Use Revise to replace a locked rate. Existing draft items keep their original band while measurements fit. Each item saves the original band. Margin is gross profit as a percentage of price. Overhead is a project amount. Customer quotations show scope and a single total. Branding supports logos and three document styles. Accounts share a Windows profile. UI roles are for trusted local use only. SQLite is unencrypted. No email password recovery, payment reversals, automatic backups or network sync. Test with sample data. UUIDs and revision checks support later migration from one JSON workspace to per-record storage.

## Upgrading from the prototype
Close the previous version. Extract into a separate folder and launch under the same Windows profile. Keep the same application ID and assembly name. On first save, SQLite takes a snapshot in the before_blazor table within the existing database. Keep an independent copy of forge.db before upgrading. Do not edit the same workspace in the older application after migration.

Existing users sign in with their usernames. Add emails through Users. Employee numbers are generated for existing records. A project expense is an explicit cash entry, separate from quoting estimates, client receipts and employee ledger transactions. Staff pay does not automatically create a project expense.

## Architecture
NativeHost provides a native MAUI title bar, BlazorWebView, SQLite, Excel, camera and print adapters. Shared is a Razor class library with no MAUI dependency. A new host registers IPlatformService and supplies the CSS and JavaScript helpers from the host web root. Only metal works is enabled. Each item retains its own type so future forms can share a project.

## 0.3 · Native builds
Windows x64 and Android ARM64 use the same shared Blazor workspace. GitHub Actions publishes only Release packages. Android requires Android 10 or later, an ARM64 OS and an up-to-date Android System WebView. Extract the APK before installing. Android uses its own private SQLite database. Removing the app deletes its local records. No cross-device sync.

Build Android with the .NET 10 MAUI Android workload and Android SDK installed.

    dotnet publish NativeHost/DotForge.csproj -p:BuildAndroid=true -c Release -f net10.0-android -r android-arm64

For repeatable signed Android upgrades set the PSFORGE_KEYSTORE_BASE64, PSFORGE_STORE_PASSWORD, PSFORGE_KEY_PASSWORD and PSFORGE_KEY_ALIAS repository secrets before distributing a production build. The fallback creates a disposable test certificate on each run. Never commit signing material. GitHub verifies the APK signature, architecture and minimum SDK. Test on a physical device before entering business data.
