# Integration checklist — Kibokit

1. Run install.ps1 -BuildOnly; confirm generation, finder, quota and serialization tests succeed, and five hook targets patch successfully. Then install.
2. Start Eyes, verify Loader/API/Manager still work and the Speedrun button opens in Menu; check screen dimensions, native font, field input, buttons and Escape/back. Change resolution and verify recovery. Open Mods separately.
3. Run Game once with custom seed 42. Check ModLoader.log for catalogue counts/fingerprint. Compare the active IDs in Developer Mode / normal mode, restart R and verify the same sack layout and key/eyes/monster spawn. Try a different seed. Confirm normal counts are 12/6/12.
4. Open Developer Mode; every candidate should exist and each visible bag has a persistent ID; check ID across restarts. Confirm frozen monster, practice invincibility/stamina, and that practice and dev cannot set records.
5. Seed preview: use seed 42; verify generated IDs. Seed finder: set required/excluded/preferred, check impossible constraints, cancellation, ranking, results use/favorite. To test exact match, require preview IDs, exclude rest, use SearchStart=42 and check range; expect seed 42. Use blank seed and verify random category. KeepSeed replay of random becomes Set Seed.
6. Timer starts at scene-ready, uses MM:SS:mmm, counts default pauses and eye view. Try alternate timer rules; they must not set default PBs. R clears scene progress. Death freezes time. Verify both Over and End (real win, not just death). Confirm optional Run info does not obscure or disable original buttons and shows splits. Send screenshots if placement needs adjustment.
7. Complete one random and one explicit seeded run on a difficulty; verify separate PBs, correct Casual/Normal/Hard labels, history and split delta. Disable SDKExample and other mods for ranked tests. Inspect `runs.tsv`. Test restart/quit history. Test favorite names, import/export with matching catalog.
8. Check config changes in Mods settings. HUD changes apply live, generation/practice/rules on next run. Check disabling mod and safe mode preserves stock gameplay; test rollback on a copied game installation.

## 1.0.1 regression checklist
- Open Settings, enter a valid SearchLimit above 1,000,000; invalid text must be rejected when starting search.
- Inspect field borders on home, favorites, import; click anywhere inside, enter seed, check long text.
- Import numeric seed and export/import file; absent file shows readable instruction.
- Load Game once, check spawn IDs, find exact key and monster start, compare preview and actual positions; two required keys must reject.
- Developer mode: collect a key, check all visible sack labels stay; compare with occlusion disabled if needed.
- Check timer top right, seed/try bottom left. Win: timer runs until End transition and stays unchanged on End; check log. Death still stops on death. Old history remains.

## 1.0.2 hotfix
- [ ] ModLoader.log contains SpeedrunTools 1.0.2 startup and Native Speedrun button created.
- [ ] Speedrun sits next to Mods, with equal letter height and baseline.
- [ ] Both buttons work after entering and leaving Game, and after resizing.
- [ ] No Unsupported hook: Speedrun.SceneEnd error; timer freezes at End.

## 1.0.3 input hotfix
- [ ] Home seed field: outline visible, digits and placeholder readable, input and paste work.
- [ ] Import seed and favorites name/comment fields: same outline and readable text.
- [ ] Resize and switch fullscreen; outline still surrounds the input without covering text.
