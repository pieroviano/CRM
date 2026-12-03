# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Overview

A WinUI 3 (Windows App SDK) + MVVM sample CRM app, ported from WPF (originally 2017). Only core WinUI controls and APIs are used on purpose (no CommunityToolkit, no third-party controls, `{Binding}` rather than `x:Bind`), because the XAML is meant to be reused on a WinUI-on-GTK implementation of the core controls. It stores customers, several contact persons per customer, and notes per customer that can carry file attachments. Data lives in PostgreSQL and is reached through Npgsql. The UI is in English, German or Spanish.

Solution: `CRM.sln`, which contains `CRM` (the WinExe app) and `CRMTests` (xunit.v3). Both target `net10.0-windows10.0.19041.0` for `win-x64`. `CRM` is unpackaged (`WindowsPackageType=None`) and self-contained (`WindowsAppSDKSelfContained`), so it runs from its output folder without installing the Windows App SDK runtime. Packages: `Microsoft.WindowsAppSDK` 2.7.0, `Microsoft.Windows.SDK.BuildTools`, `Npgsql`.

## Build and test

```
dotnet build CRM.sln
dotnet build CRM.sln -c Release
cd CRMTests/bin/Debug/net10.0-windows10.0.19041.0/win-x64 && ./CRMTests.exe
cd CRMTests/bin/Debug/net10.0-windows10.0.19041.0/win-x64 && ./CRMTests.exe -class "CRM.Windows.FrmNote.Tests.FrmNoteVMTests"
cd CRM/bin/Debug/net10.0-windows10.0.19041.0/win-x64 && ./CRM.exe   # run the app
```

- **Close a running `CRM.exe` before building**, or the apphost copy fails.
- **The tests are integration tests.** They need a live PostgreSQL database set up from `SetUpCrmDb.sql` (the root `Dockerfile` builds a `postgres` image that does this on first start: `docker build -t crm-db .` then `docker run -d -e POSTGRES_PASSWORD=<pw> -p 5432:5432 crm-db`), a `Config.xml` with valid credentials in the output directory, and an existing `pathCustomerFolders`. `CRMTests/TestCases/TestCase.cs` inserts and deletes fixture rows with id/cid `9999` directly in the real database.

## Runtime configuration

`CRM/Config.xml` is copied to the output directory and read from the **current working directory** by `Config.LoadConfig()`. It holds:
- the connection string parts (server, databaseName, user, password)
- `pathCustomerFolders`, the root folder for per-customer attachment folders. If this folder is missing, the app shows a message and calls `Environment.Exit(0)`, and that includes test runs.
- `language`: `default`, `de` or `es`. This setting picks `Resources/Strings{Default,German,Spanish}.xaml`. These files are data, not XAML pages: they are embedded resources, parsed with `System.Xml.Linq` (`x:Key` becomes the key, the element text the value) into a `Dictionary<string, object>` exposed as `Config.Strings` and `ViewModelBase.Strings`. XAML binds with `{Binding Strings[Key]}`. User-facing strings are keys in these dictionaries, so add a new key to all three files.

## Architecture

- **Model layer (`CRM/Model`)**
  - `ModelBase` runs raw SQL over Npgsql: `LoadTable` returns a `DataView`, and there are also `ExecuteScalar` and `ExecuteActionQuery`. Errors go to `Notifier.ShowMessage`; they are not thrown.
  - `Model` is a lazy singleton (`Model.GetModel()`) that caches the `Customers`, `ContactPersons` and `Notes` DataViews.
  - `DefTbl*` classes describe each table's name and columns as `ColDef` structs (name plus `ColTypes`). Use them instead of hard-coded column names.
  - `SqlStatements` builds SQL by string concatenation: `BuildInsert`, `BuildUpdate` and `ConvertToSql` take a `Dictionary<ColDef, object>`. Queries filtered by cid use an `XXX` placeholder that callers swap out with `.Replace("XXX", cid)`. Nothing is parameterized.
- **Pages (`CRM/Pages`)**
  - The pages are Start, ListOfCustomers and Cockpit. Each is a triple: `X.xaml`, a `Page` that sets its `DataContext` to `XVM` in XAML; `XView.xaml`, a UserControl holding the layout; and `XVM.cs`.
  - The static `Navigator` caches page instances and switches them by setting `App.MainWindow.Content` (the static main `Window`, created in `App.OnLaunched`).
  - `Navigator.RegisterUpdateMethod` and `UpdateTablesAsync` are a simple refresh bus. VMs register reload delegates, and `UpdateTablesAsync` fires them with `Task.Run` after a write.
- **Edit dialogs (`CRM/Windows`)**
  - FrmCustomer, FrmContactPerson and FrmNote follow the same View/VM triple pattern. Each is a separate `Window` hosting its View; the VM gets the window as `Owner` (nullable, tests pass `null`) and `CloseWindow()` calls `Owner?.Close()`. Show with `Activate()`.
  - Their VMs inherit `FrmBase` → `ViewModelBaseCloseableWindow` → `ViewModelBase`. That base is `INotifyPropertyChanged` and, in DEBUG builds, checks property names.
  - `FrmBase` collects edited values in a `Map` keyed by `ColDef`. `Submit()` runs in `EntryMode.New` or `EntryMode.Edit`. For a new row it generates the id with `MAX(id)+1`, and the query runs asynchronously through `Task.Run`, tracked in `Model.Tasks` (a `List<IAsyncResult>`).
- **Attachments**: `FrmNoteVM` picks files with `FileOpenPicker` (initialised with the window handle) and copies them into `{pathCustomerFolders}\{cid}\` (`CopyAttachment` is async because the overwrite prompt is awaited), and `CockpitVM` opens them with `Process.Start` and `UseShellExecute = true`.
- **Commands**: `RelayCommand` is the `ICommand` implementation (`System.Windows.Input.ICommand` is also the WinUI interface).
- **Tables**: `CustomControls/TableControl` is a UserControl built from core controls (header row plus `ListView`). It shows a `DataView` (`ItemsSource`), exposes the selected row as the original `DataRowView` (`SelectedItem`), hides columns listed in `IgnorableColumns` (comma separated), and can show a template-selected leading column (`LeadingColumnTemplateSelector`/`LeadingColumnCommand`, used for the attachment icon). Left click on a header sorts, right click opens the filter flyout; filters are combined into `DataView.RowFilter` and are always available (no `#if !DEBUG`).
- **Notifier**: never call a UI message API directly. Use `Notifier.ShowMessage` / `ShowMessageBlocking` / `ConfirmAsync`. The app installs `DialogNotifier` (queued `ContentDialog`s on the active window, `Win32 MessageBox` for the blocking variant used before a window exists); without one (tests) `NullNotifier` writes to stderr and `ConfirmAsync` returns false.
- **Threading**: WinUI throws when `PropertyChanged` is raised off the UI thread, and VMs do that from `Task.Run`. `ViewModelBase.OnPropertyChanged` therefore marshals through `UiDispatcher.Post` (set in `App.OnLaunched`; runs inline when unset, as in tests). Use `UiDispatcher` for any other UI access from background threads, and keep WinUI object creation out of VM constructors and properties so tests can create VMs without the WinUI runtime.
- **WinUI binding**: the default binding mode is OneWay, so editable controls need `Mode=TwoWay` explicitly. There is no wait cursor and no `CommandManager`.

Do not use `Delegate.BeginInvoke`: it throws `PlatformNotSupportedException` on .NET Core/5+. Background work uses `Task.Run`.

`dotnet test` is not used: the .NET 10+ SDK rejects VSTest mode for xunit.v3 projects. Run the test executable from its output directory, because `Config.xml` is read from the working directory.
