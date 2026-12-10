# Real Walking 0.10.14 Release candidate

Baseline: Git `263edf3` (Release v0.10.13), Mod metadata 0.10.13, assembly 0.10.13.0. This candidate increments them to 0.10.14 and 0.10.14.0; Mod ID 165310 and assembly identity remain unchanged.

## Changes

- Compatibility: Supports first-person walking on the new park roads introduced with the Park Adventures update. The maintainer confirmed successful in-game walking tests on Cities: Skylines II 1.7.0f1 on December 8, 2026. This is compatibility confirmation, not a new navigation algorithm or a claim that every park asset was tested. Publishing metadata now targets 1.7.*; only 1.7.0f1 is explicitly confirmed here.
- Performance: Fixed periodic first-person camera stutter by reusing the camera system's controller reference instead of repeatedly searching the scene. The compatibility fallback caches only the component and reacquires it when destroyed or when the game world changes. Position, orientation, mode and height are still read live.
- Controls: Restored the game's native pause/resume shortcut in first person, including custom bindings. Walking and mouse look remain available while the simulation is paused.

The native shortcut barrier previously exempted only Speed 1/2/3. It now also exempts Pause Simulation and Resume Simulation. No key polling, pause toggle callback, simulation speed write or replacement input action was added. The native UI and input routing retain responsibility for press/hold/release, keyboard focus, menus and custom bindings. Existing free-flight height controls use R/F, with no Space action to conflict.

The camera system already owns and recreates its controller, and destroys it on system disposal. The adapter reads that existing reference without invoking recovery or changing entry timing. Its legacy reflection fallback is retained; Unity null semantics detect destroyed cached components, World changes invalidate the fallback, and disposed Worlds fail safely.

## Internal validation

Changed files:

- `src/Bootstrap/RWFpcAdapter.cs`: reuse the owner's live component and safely cache only the compatibility fallback.
- `FPCSource/Systems/FirstPersonCameraSystem.cs`: expose a read-only internal accessor for the existing controller.
- `FPCSource/CameraInput.cs`: exempt the native pause/resume action names from the existing shortcut barrier.
- `RealWalking.csproj`, `Properties/PublishConfiguration.xml`, `Properties/ReleaseNotes.md`: patch version, native shortcut documentation and English changelog.
- `Check-Environment.ps1`, `PUBLISH_EXISTING_165310.ps1`: align existing version guards with 0.10.14; neither deployment nor publishing scripts were executed.
- `tools/check_release_structure.py`: correct stale version/schema assertions and verify the assembly version.
- `tests/ReleaseFixes/ReleaseFixes.csproj`, `Harness.cs`, `VerifyRelease.ps1`: internal executable contract tests and final assembly/package/protected-source checks; excluded from runtime compilation and distribution.
- `docs/RELEASE_0.10.14.md`: engineering notes and manual acceptance checklist.

Previous local performance instrumentation was archived in the pre-change backup; active runtime files were restored from the formal baseline before applying the three functional changes. Original normal logs and Ctrl+Shift+V overlays remain intact. The pre-existing `Library/ilpp.pid` worktree change is a toolchain artifact, not a gameplay change or a packaged file.

```powershell
& "$env:ProgramFiles\dotnet\dotnet.exe" run --project tests/ReleaseFixes/ReleaseFixes.csproj
& ./tests/ReleaseFixes/VerifyRelease.ps1 -CandidateRoot '<isolated candidate directory>'
```

Protected source checks default to the fixed v0.10.13 baseline `263edf3`; use `-BaselineRef '<commit or tag>'` to select another baseline explicitly.

The executable tests link the actual CameraInput and adapter sources against engine substitutes. They cover owner reuse, fallback hits and reacquisition, live state reads, destroyed objects, World replacement/disposal, mode changes and reentry, native shortcut exemptions, custom binding preservation, movement/look cancellation, R/F bindings and barrier disposal/reentry. They do not emulate Unity, actual UI focus routing or real key repeat.

The assembly checks verify version/identity, localization, owner/fallback code, native shortcut exemptions, Harmony/native post-processing outputs and exclusion of performance instrumentation. Protected source checks require the other 59 C# files to match the formal baseline. The three repository structure/localization/documentation checks also run. Source and automated tests are not in-game verification.

The repository's structure check had stale 0.10.12-rc27/AccessLevel assertions. They are updated for the current metadata schema, which already removed AccessLevel in the 0.10.13 formal version. Visibility is controlled on the existing Paradox listing.

## In-game acceptance record

Only the Park Adventures walking result has been confirmed by the maintainer in this conversation. Other items remain unconfirmed; the checklist below is retained for reference.

| Test | Game version | Result | Confirmation date |
| --- | --- | --- | --- |
| Camera stability | Not recorded | Not confirmed | — |
| Pause / Resume, default and custom bindings | Not recorded | Not confirmed | — |
| Park Adventures new park roads | 1.7.0f1 | Maintainer confirmed normal first-person walking; individual road types were not recorded | 2026-12-08 |

The date records the maintainer's confirmation, not an independently recorded test date.

### Remaining acceptance checklist

1. Exit the game, preserve the currently installed complete mod folder outside Mods, then replace it with the candidate's complete CS2RealWalkingG1Bridge folder. Avoid loading a subscribed copy at the same time.
2. Load the usual city. Enter with Alt+F at the nearest valid walking surface. Stand still and turn for 30–60 seconds; compare with 0.10.13 and confirm the roughly 0.24-second stutter is absent. No F8/F9/F10 diagnostics exist in this build.
3. Press the native pause key (Space by default) once, hold briefly, and release: verify a single transition to pause. Walk and turn while paused, including entering with Alt+F while already paused; press again to resume. Repeat in free flight. R/F, WASD, mouse, Shift and exit must remain normal.
4. Test a text field and open menus: the shortcut should obey the game's existing keyboard focus rules. Temporarily rebind the native shortcut in game settings and repeat pause/resume; restore the binding afterward. Confirm the original behavior after leaving first person.
5. Leave/reenter first person, switch navigation/free flight, then reload the save and load another city; confirm no stale camera coordinates or missing reference exceptions.
6. Walk on sidewalks/pedestrian roads, stairs, bridges and underground surfaces. Check direct height following and layer/boundary guards. Board/disembark a stopped public transport vehicle and verify the stop strip. Verify Alt+F still selects the nearest safe surface before switching camera.

No navigation frequency, geometry algorithm, Buffer access permissions, interpolation, movement speed, height tracking, public transport logic or paused-walking/entry scheduling was changed. These gameplay regressions still require the steps above; identical source is evidence of limited change scope, not proof of runtime behavior.

## Build, packaging and rollback

The official Mod.props/Mod.targets Release build and post-processor are used. OutputPath and LocalModsPath are redirected to a new workspace-only candidate directory, because the ordinary Build.cmd auto-deploys to the installed mod. No publish target is invoked. The installed package, original bin/Release artifacts and existing backups remain unchanged.

The candidate ZIP contains the complete mod folder, required license notices, publishing Properties (metadata/thumbnail/changelog) and install instructions. It excludes source backups, tests, diagnostic tools, logs and temporary files. After in-game acceptance, use the existing listing 165310 and the official publisher workflow; this task performs no upload.

Pre-change source, metadata, first/second-round diagnostic work and the actually installed folder are preserved in `backups/BeforeRelease_0.10.14_20261115_005834/`. `InstalledLocalMod/` restores the exact pre-task installation; `StableRelease/net48/` restores the formal stable binaries. Exit the game before restoring an entire folder. The older stable baseline `backups/PerfBaseline_20261114_232159/` is also retained.
