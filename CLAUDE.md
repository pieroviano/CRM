# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Overview

A WPF + MVVM sample CRM app from 2017. It stores customers, several contact persons per customer, and notes per customer that can carry file attachments. Data lives in PostgreSQL and is reached through Npgsql. The UI is in English, German or Spanish.

Solution: `CRM.sln`, which contains `CRM` (the WinExe app) and `CRMTests` (MSTest). Both target `net48`.

## Build and test

```
dotnet build CRM.sln
dotnet build CRM.sln -c Release
dotnet test CRMTests/CRMTests.csproj
dotnet test CRMTests/CRMTests.csproj --filter "FullyQualifiedName~FrmNoteVMTests"
```

- The projects are being migrated from old-style csproj with `packages.config` to SDK-style. As of that migration, `dotnet build` fails with MSB3822/MSB3823 because `Properties/Resources.resx` holds non-string resources. Fixing it needs `GenerateResourceUsePreserializedResources` and a `System.Resources.Extensions` reference, or a build with Visual Studio's MSBuild.
- **Build in Release to get table filtering.** In `CustomControls/TableControlDv.cs`, the column-filter code sits behind `#if !DEBUG`, because it breaks the XAML designer.
- **The tests are integration tests.** They need a live PostgreSQL database set up from `SetUpCrmDb.sql` (the root `Dockerfile` builds a `postgres` image that does this on first start: `docker build -t crm-db .` then `docker run -d -e POSTGRES_PASSWORD=<pw> -p 5432:5432 crm-db`), a `Config.xml` with valid credentials in the output directory, and an existing `pathCustomerFolders`. `CRMTests/TestCases/TestCase.cs` inserts and deletes fixture rows with id/cid `9999` directly in the real database.

## Runtime configuration

`CRM/Config.xml` is copied to the output directory and read from the **current working directory** by `Config.LoadConfig()`. It holds:
- the connection string parts (server, databaseName, user, password)
- `pathCustomerFolders`, the root folder for per-customer attachment folders. If this folder is missing, the app shows a message and calls `Environment.Exit(0)`, and that includes test runs.
- `language`: `default`, `de` or `es`. This setting picks `Resources/Strings{Default,German,Spanish}.xaml`, which is loaded as a `ResourceDictionary` and exposed as `Config.Strings` and `ViewModelBase.Strings`. User-facing strings are keys in these dictionaries, so add a new key to all three files.

## Architecture

- **Model layer (`CRM/Model`)**
  - `ModelBase` runs raw SQL over Npgsql: `LoadTable` returns a `DataView`, and there are also `ExecuteScalar` and `ExecuteActionQuery`. Errors go to a `MessageBox`; they are not thrown.
  - `Model` is a lazy singleton (`Model.GetModel()`) that caches the `Customers`, `ContactPersons` and `Notes` DataViews.
  - `DefTbl*` classes describe each table's name and columns as `ColDef` structs (name plus `ColTypes`). Use them instead of hard-coded column names.
  - `SqlStatements` builds SQL by string concatenation: `BuildInsert`, `BuildUpdate` and `ConvertToSql` take a `Dictionary<ColDef, object>`. Queries filtered by cid use an `XXX` placeholder that callers swap out with `.Replace("XXX", cid)`. Nothing is parameterized.
- **Pages (`CRM/Pages`)**
  - The pages are Start, ListOfCustomers and Cockpit. Each is a triple: `X.xaml`, a `Page` that sets its `DataContext` to `XVM` in XAML; `XView.xaml`, a UserControl holding the layout; and `XVM.cs`.
  - The static `Navigator` caches page instances and switches them by setting `App.Current.MainWindow.Content`.
  - `Navigator.RegisterUpdateMethod` and `UpdateTablesAsync` are a simple refresh bus. VMs register reload delegates, and `UpdateTablesAsync` fires them with `BeginInvoke` after a write.
- **Edit dialogs (`CRM/Windows`)**
  - FrmCustomer, FrmContactPerson and FrmNote follow the same View/VM triple pattern.
  - Their VMs inherit `FrmBase` → `ViewModelBaseCloseableWindow` → `ViewModelBase`. That base is `INotifyPropertyChanged` and, in DEBUG builds, checks property names.
  - `FrmBase` collects edited values in a `Map` keyed by `ColDef`. `Submit()` runs in `EntryMode.New` or `EntryMode.Edit`. For a new row it generates the id with `MAX(id)+1`, and the query runs asynchronously through delegate `BeginInvoke`, tracked in `Model.Tasks`.
- **Attachments**: `FrmNoteVM` copies attached files into `{pathCustomerFolders}\{cid}\`, and `CockpitVM` opens them with `Process.Start`.
- **Commands**: `RelayCommand` is the `ICommand` implementation.

The code relies on `Delegate.BeginInvoke`. That works on .NET Framework but throws `PlatformNotSupportedException` on .NET Core/5+, so it is one thing to check before retargeting.
