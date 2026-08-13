# MIRACLES PC App

This is the native Windows desktop MIRACLES character tool. It opens as a normal Windows program and stores characters locally on the PC.

## Included Screens

- Character selector with a 50-profile local limit.
- Separate blank/simple enemy sheet storage.
- Profile editor.
- Stats and skills editor.
- Stat lock and level-up workflow.
- Active/passive ability library.
- Combat profile, passive skills, and combat ability library.
- Battle runner with adjustable turn order, visible HP/status, and active-only ability display.
- Stat/skill roll tool.
- Combat ability use tool.
- Visual character sheet.
- Sheet text export.
- Sheet image export.
- `.MIRACLES` character/enemy export and import.
- Pasted official MIRACLES sheet text import.

## Build A Windows .exe

Install the .NET 10 SDK on Windows, then run:

```powershell
.\build-windows-exe.ps1
```

The default framework-dependent `.exe` will be published to:

```text
publish\windows\MIRACLES.exe
```

Run `.\build-windows-exe.ps1 -SelfContained` to create an optimized, single-file standalone build at `publish\win-x64-standalone\MIRACLES.exe`.

## GitHub Builds

Pushes and pull requests to `main` automatically build the optimized standalone executable on a GitHub-hosted Windows runner. The finished `MIRACLES.exe` is available as a workflow artifact; generated binaries are not stored in source control.

## Repository Files

- `Program.cs` contains the Windows application.
- `MiraclesPcApp.csproj` defines the .NET project and runtime optimization settings.
- `build-windows-exe.ps1` creates framework-dependent or optimized standalone builds.
- `.github/workflows/build-windows.yml` verifies every change and packages the executable.
- `global.json` keeps local and GitHub builds on the same .NET SDK feature band.

## Storage

Characters are saved locally at:

```text
%APPDATA%\MIRACLES\miracles-state.json
```
