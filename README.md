# SSMS AutoExpand

An extension for SQL Server Management Studio 22. After you connect to a server, it expands
Object Explorer to **Databases → *database* → Tables** and selects the Tables folder.

## Which database

- If you chose a database under *Connect to database* in the connection dialog, that database is
  expanded.
- If you left it at `<default>` and the server has exactly one user database, that one is expanded.
- Otherwise it stops at the expanded Databases folder.

System databases and database snapshots are never picked. Database names are matched
case-insensitively.

Selecting another node in Object Explorer, with the mouse or keyboard, while it is expanding stops it. Each level gets
30 seconds to load before it gives up.

## Requirements

- SQL Server Management Studio 22
- Visual Studio 2026 (MSBuild) to build the VSIX
- .NET SDK 10 to run the tests

## Install

Run from the repository root:

```powershell
.\install.ps1
```

It builds the VSIX in Release and installs it into SSMS 22, replacing any earlier version. If SSMS is
running, it asks before closing it.

To remove it, close SSMS and run:

```powershell
.\uninstall.ps1
```

## Build

To build the VSIX without installing it:

```powershell
& "C:\Program Files\Microsoft Visual Studio\18\Professional\MSBuild\Current\Bin\MSBuild.exe" `
    src\SsmsAutoExpand\SsmsAutoExpand.csproj /restore /p:Configuration=Release
```

The VSIX ends up in `src\SsmsAutoExpand\bin\Release\net48\SsmsAutoExpand.vsix`.

## How it works

SSMS has no public API for Object Explorer, so the extension finds Object Explorer's `TreeView` by
reflection on `IObjectExplorerService`. It polls the tree for new server nodes every 500 ms, then
expands each level and waits for its children to finish loading before going one level deeper. The
compile-time references to SSMS assemblies point at the default SSMS 22 install path
(`C:\Program Files\Microsoft SQL Server Management Studio 22\Release`); none of them ship in the VSIX.

## Output

Every connection writes one line to the **SSMS AutoExpand** pane under *View → Output*, for example:

```
16:25:18 MYSERVER: expanded SalesDb/Tables in 2962 ms
16:26:02 MYSERVER: stopped at Databases: 11 user databases in 1204 ms
16:27:40 MYSERVER: aborted: user interaction in 850 ms
```

If a future SSMS update changes the Object Explorer internals the extension relies on, it logs
`Object Explorer internals not found — extension inactive` and does nothing else.
