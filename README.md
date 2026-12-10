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

## Install

Requires SQL Server Management Studio 22.

1. Download `SsmsAutoExpand-<version>.zip` from the
   [latest release](https://github.com/PolarbearDK/ssms-autoexpand/releases/latest) and extract it.
2. In the extracted folder, run:

   ```powershell
   powershell -ExecutionPolicy Bypass -File .\install.ps1
   ```

It installs the VSIX into SSMS 22, replacing any earlier version. If SSMS is running, it asks before
closing it. `-ExecutionPolicy Bypass` is needed because Windows blocks scripts downloaded from the
internet.

To remove it, close SSMS and run:

```powershell
powershell -ExecutionPolicy Bypass -File .\uninstall.ps1
```

## Build from source

Requires Visual Studio 2026 (MSBuild) and SSMS 22; the build references SSMS assemblies from its
install folder. The tests need the .NET SDK 10.

To build and install into SSMS 22 in one step, run from the repository root:

```powershell
.\install.ps1
```

To build without installing:

```powershell
.\build.ps1
```

It writes the release files to `artifacts\`: `SsmsAutoExpand.vsix` and `SsmsAutoExpand-<version>.zip`
(the VSIX with `install.ps1` and `uninstall.ps1`).

## Versioning and releases

[GitVersion](https://gitversion.net) computes the version from Git tags at build time
(`GitVersion.yml`), so it is never edited by hand. On a commit tagged `v1.2.0` the version is
`1.2.0`. Commits after that tag build as `1.2.1-N`, where N counts commits since the tag. The VSIX
manifest needs a numeric version, so it gets `1.2.0.0` and `1.2.1.N` respectively.

To release:

```powershell
git tag v1.2.0
git push origin v1.2.0
.\build.ps1
gh release create v1.2.0 artifacts\SsmsAutoExpand-1.2.0.zip artifacts\SsmsAutoExpand.vsix --generate-notes
```

Build from a clean working tree on the tagged commit, or the version won't match the tag.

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
