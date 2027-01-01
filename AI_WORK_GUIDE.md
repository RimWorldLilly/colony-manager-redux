[Project README](README.md) | [Common Development Guidelines](https://github.com/RimWorldLilly/RimWorldModBase/blob/master/README.MD)

# AI Work Guide — Lilly's Colony Manager

## Project identity

- Mod name: Lilly's Colony Manager
- Previous name: Colony Manager Redux
- PackageId: `Lilly.ColonyManagerRedux`
- Supported game version: RimWorld 1.7 only
- Target framework: `net10.0`
- Main assemblies: `ColonyManagerRedux.dll` and `ColonyManagerRedux.Managers.dll`
- Runtime dependencies declared in About: Harmony, ilyvion's Laboratory, and Lilly Framework.
- Purpose: Def-based colony-management jobs and tabs for hunting, forestry, livestock, foraging, resource gathering, power, production, trading, and optional integrations.

Read [README.md](README.md) for user-facing features, installation requirements, and attribution details. Preserve upstream authorship, the existing MIT software/documentation license, the original content license, and the attribution notices when changing project content.

## Repository layout

- `About/`: mod metadata and version.
- `Common/`: shared Defs, languages, patches, and textures.
- `Odyssey/`: Odyssey-specific Defs and content.
- `Integrations/`: optional compatibility content and its per-integration load folders.
- `Source/ColonyManagerRedux/`: core mod assembly.
- `Source/ColonyManagerRedux.Managers/`: manager jobs, tabs, and their implementation.
- `Source/ColonyManagerRedux.<Integration>/`: optional integration assemblies.
- `Source/ColonyManagerRedux.BridgeTools/`: bridge tooling; its output is `1.7/BridgeTools`, not the normal mod Assemblies folder.
- `Source/*.Tests/`: automated test projects.
- `ColonyManagerRedux.sln`: solution containing runtime, integration, BridgeTools, and test projects.
- `Directory.Build.props` and `Directory.Build.targets`: shared MSBuild imports and the RimWorld 1.7-only guard.
- `.deps/refs/`: tracked third-party reference assemblies used by the optional integration projects.

## Build configuration

Use the repository-root [Build.bat](Build.bat) on Windows. It checks .NET SDK 10, the shared source dependencies, the Lilly Framework assembly, and the tracked third-party reference DLLs before invoking the solution's Release build.

Required source dependency layout:

- `../rimworld-utils`: provides `Common.props`, `Common.targets`, and shared build tooling. `Directory.Build.props` imports it directly.
- `../ilyvion.Laboratory`: required by projects that set `UseLaboratory=true`.
- `../RealisticOrbitalTrade`: source project used by the Realistic Orbital Trade integration.
- `Lilly-Framework` under the repository root: provides `Assemblies/Lilly.Framework.dll`.

The RimWorld API reference is supplied through the existing `Krafs.Rimworld.Ref` NuGet package configuration in `rimworld-utils/Common.props`. Do not add ad-hoc Assembly-CSharp, Unity, or Harmony reference paths without checking that shared configuration first. HarmonyMod and optional integration API references are read from `.deps/refs`.

The Release solution configuration builds the core and integration assemblies. The test projects are not enabled in the solution's Release build configuration; they use Debug configuration and the `../Third-Party/DevTools` checkout. Do not report tests as run merely because the Release solution build passed.

Expected outputs:

- `1.7/Assemblies/ColonyManagerRedux.dll`
- `1.7/Assemblies/ColonyManagerRedux.Managers.dll`
- `Integrations/<name>/1.7/Assemblies/ColonyManagerRedux.<name>.dll`
- `1.7/BridgeTools/` for the BridgeTools project.

GitHub Actions uses `.github/workflows/build.yml` for the Windows/.NET SDK 10 build and commits changed mod assemblies to the current default branch. The existing `.github/workflows/ci.yml` continues to create the install-ready package artifact; `.github/workflows/release.yml` continues to publish tagged releases.

## Project-specific development notes

- Manager jobs and tabs are Def-based. Third-party mods can extend them through the public manager definitions and base classes.
- When adding a setting, pin test-scene state. A new global `Settings` value read by job code needs an explicit default in the scene setup and a corresponding test case.
- Every public field on a built-in manager default-settings class must be represented in that job's `DefaultSeeds`, either by `.Seed(...)` or a handled `.Custom(...)`.
- When changing a public extension point used by mod authors (ManagerDef fields, manager comps, or public/protected members and behavior of manager base classes), update the separate `colony-manager-redux.wiki` repository. Keep wiki changes available for review; do not push wiki changes unless explicitly requested.
- Keep project-specific tests and the user-facing README accurate when behavior or extension APIs change.

## Scope and verification

The mod targets RimWorld 1.7 only. Preserve the existing project system and dependency model instead of replacing it with a generic single-project template. Separate Release compilation results from automated test results and in-game verification. A successful build does not establish that the mod was tested in RimWorld.
