# Eyes Speedrun Tools 1.0.3-preview — Kibokit

For Eyes 2.2 Windows, Unity 4.1.2f1 and the tested Eyes Mod Suite 0.9.0 (Loader 0.3.0 / API 0.2.0 / Manager 0.5.0). Source distribution; no game assets or original game DLLs included. In-game interface uses native NGUI UILabel, UIInput, UIEventListener and existing UIFont / effects / click sounds if available, not IMGUI. Layout is an untested first pass.

## Install
Close Eyes. Extract the ZIP to its own directory, open PowerShell there:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\install.ps1 -BuildOnly
powershell -NoProfile -ExecutionPolicy Bypass -File .\install.ps1
```

The first command compiles the modified Loader and the mod against the local game DLLs, runs pure C# generator tests, and patches copies with Mono.Cecil. It does not modify game files. The second does the same then installs. It automatically backs up every affected file. Mono.Cecil 0.11.5 net40 is downloaded from NuGet, or pass `-CecilPath 'C:\path\Mono.Cecil.dll'`. `-GamePath` overrides the usual Desktop path. There is no need to use dnSpy. The installed loader still reports 0.3.0 for compatibility; the hook list now additionally supports Environment.Awake, Environment.Start, Girl.Update, LoadScene.OnClick and playAgainButton.OnClick. Existing API/manager and firstpass are retained. The installer targets the known Suite 0.9.0 runtime source, so do not use it over another modified fork of 0.3.0.

`rollback.ps1` restores files from the most recent Speedrun-specific snapshot (or use `-BackupName` for a named snapshot), refusing to overwrite files that changed subsequently. It preserves settings and run data. To temporarily disable the mod, use Mods, or use Suite safe mode. No original DLL distribution is required.

## Controls
- Main menu: **Speedrun** next to Mods. Enter a decimal seed 0–4294967295 and click apply. Clear = new random seed. Escape/back closes the window. All settings are in Mods > Eyes Speedrun Tools > settings, or `Config/SpeedrunTools.cfg`.
- R fully reloads Game; also works in End and Over when DirectRestart is enabled. KeepSeed replays the current seed; a previously known random seed replay is classified as Set Seed. Turning KeepSeed off generates a new seed on a blank CustomSeed; explicit custom seed stays explicit.
- Timer uses Stopwatch ticks, format MM:SS:mmm, starts at end of Environment.Start by default, stops at the original call to Application.LoadLevel("End") on victory (before scene loading), on death as before, or upon entering End/Over as fallback. Default real time includes pause/map and eye camera, excludes scene loading. Optional alternate rules are unranked, to avoid mixing timings in six categories. Start-on-movement uses movement input; loading option includes known menu/restart request only. Timing is local, not an external leaderboard-grade verifier.
- Final time is displayed in End (victory) and Over (death). Run info is optional and opens only on click; normal buttons are not disabled on these scenes. Placement must be visually checked in actual Unity.
- Start Game once before using Seed Preview/Finder. Before Environment.Start, the mod captures every original active candidate sack tagged sack0/1/2, plus eyes and keys; ID order is stable (floor, then hierarchy name + local positions, ordinal comparison). It refuses duplicate keys rather than silently using nondeterministic order. Actual catalogue counts are discovered locally; no fictional counts. Catalogue fingerprint separates incompatible records. Original quota 12/6/12, 30 total; eye quotas 2/3/4 per floor by difficulty. Independent deterministic streams for sacks, eyes, keys, initial monster location. Subsequent AI and audio random behavior remain original and are not seeded/replayed by this mod.
- Developer mode (or toggle in menu) spawns all potential sacks, shows projected native labels above fixed sack, key (K1...) and monster (M1...) locations, including inactive or collected points, and freezes AI by default. Label size/distance/occlusion configurable. All practice/developer runs are unranked. Practice options: invincibility, stamina refill, freeze monster (does not remove the object to avoid breaking original references).
- Seed Finder cycles Any -> Required -> Excluded -> Preferred, checks floor quotas, searches bounded uint range on one background thread, cancellation and result progress. With ranking on, keeps top N matching seeds by number of preferred sacks, key locations and monster starts, ties by numeric seed; ranking only within searched range, not a guarantee of globally optimal seed. Without ranking stops after N. Exact full layout: require 30 locations and exclude all remaining. Search can return no results; it never invents a matching seed. The RNG is custom v1, not the game's stock Unity random seed. No Unity APIs on worker thread.
- Personal Best: Casual, Normal, Hard × Random Seed / Set Seed. Only successful, valid runs under default timing/generation rules. Other unknown loaded mods make runs unranked (disable SDKExample and any gameplay mods; core API/manager/test overlay allowed). This conservative local validation is not tamper-proof. Disabling validation or other-mod check also makes runs unranked. Each sack collection stores time, live delta compares to the best run's same ordinal split. Run history includes victories, deaths, quits, resets and leaving scene. Attempts/deaths/restarts are session counters. History off still retains new best runs.
- Preview shows the 30 chosen IDs for the typed seed or latest run; favorites can be named and reused. Export creates `seed-export.txt` and `history-export.tsv`. Import opens a native input page. Enter a numeric seed directly or choose import file (seed-import.txt first, seed-export.txt as fallback). Ctrl+V is supported where the old Unity clipboard accessor is available. Imported histories are deliberately not inserted into local PBs; export is for sharing/statistics. No official records or game files are modified by import.

## Data paths
`Config/SpeedrunTools.cfg` — settings (Manager's key=value format, no sections).
`Config/SpeedrunTools/catalog.txt` — generator version, floor counts, fingerprint.
`Config/SpeedrunTools/sack-ids.txt` — IDs, floor tag, stable hierarchy/coordinates.
`Config/SpeedrunTools/runs.tsv` — history, splits, record eligibility; PBs computed from this.
`Config/SpeedrunTools/favorites.tsv` — named seeds.
`Logs/ModLoader.log` — initialization, catalogue diagnostics and errors.

## Preview limitations
The C# sources were checked against the supplied decompiled code and the previously working Suite sources. The golden vector was computed independently. Windows C# compilation, native UI positions/interaction, Mono.Cecil patching and runtime behavior have not been executed by the author in this environment. BuildOnly runs the supplied C# unit tests locally. See TESTING.md. Do not treat preview as a validated release until the integration tests pass.

## 1.0.1 fixes
- Manager 0.5.0 caps sliders at one million; SearchLimit is now a text setting validated at search time (1–100,000,000).
- Start Game once after upgrade to refresh catalogue v2 with key/monster counts. Existing seed algorithm and fingerprints for exports are unchanged. IDs for K/M are also written to spawn-ids.txt. Finder has a dedicated key/monster page and validates impossible one-of-N constraints.
- HUD default migrates to top right once; seed/attempt information is separate in bottom left. All native text fields now have a visible border.
- Fixed-position developer labels are independent of active objects and the original message panel. Occlusion skips item, trigger and player colliders. Actual key-pickup reproduction and UI positions require testing in Unity.
- PBs use a separate timing-rule fingerprint (-end2), because old wins stopped earlier. Existing runs, favorites and seeds are kept; old victories remain in history, but are not compared to the new timing rule.
- Installer adds a direct End transition hook, checks the original LoadLevel call and is idempotent on repeated installation. BuildOnly must pass before install.

## 1.0.2 hotfix
- Register Speedrun.SceneEnd in the runtime supported-hook list before Host.Awake subscribes.
- The menu button waits for EyesModsButton/ModsLabel, matches its font and actual world scale, and sits to its right on the same baseline. No manager changes required.
- Reinstall with install.ps1 (not just the mod DLL): the runtime also changed. Existing catalogue, generation rules and records are retained.

## 1.0.3 input hotfix
- All native text fields now use four thin NGUI edge strips rather than overlapping filled quads. This avoids covering the text when old NGUI renders separate materials out of widget-depth order.
- No changes to the runtime, hooks, configuration format, seed generation or saved runs. Use the existing install.ps1 workflow.
