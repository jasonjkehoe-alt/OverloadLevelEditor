# Editor sign-glow fix — December 8, 2026

## Diagnosis header

- **Log verified:** editor exe rebuilt Dec 8, 2026, 08:20:40 CT
  (`OverloadLevelEditor.dll` 1,071,104 B, fresh timestamp), `dotnet build`
  on `OverloadLevelEditor_CS.sln` -c Debug: **0 errors** (2,380 pre-existing
  CA1416 platform warnings, same class as the Dec 4 build log; none in the
  edited region). PRE `.sp` = live L1 `.sp` SHA-256
  `aac15204e3343711bb73697b7b67589037cdad35c70fd52032c676be23570287`
  (28,540,568 B, Dec 7 GRUNTA deploy). POST `.sp` =
  `D:\temp\sign-glow-test\d3_sp_level01.sp` SHA-256 `b09237befc24`
  (29,559,815 B).
- **Trigger anchor:** direct editor export of
  `D:\grunta-outside-wt\output\d3_sp_level01\d3_sp_level01.overload` with
  the exact flags the converter uses (`--export-sp --out-sp --editor-root
  --textures-dir`), Dec 8, 2026 ~08:21 CT:
  `[SUCCESS] Exported .sp in 27268 ms (29559815 bytes)`.
- **Control check:** PRE verifier on the live `.sp` (`--expect pre`) PASS —
  data screens at 0.42, rib grids 0.38–0.42, ribbed1 0.36, violet `_Color`
  tint on exactly 7 ribbed1-based materials. POST verifier on the new export
  (`--expect post`) PASS — screens 1.0, grids 0.90–1.0 in their own hue,
  ribbed1 and its dim variants byte-identical to PRE, violet tint gone
  (0 holders). Python editor test suite: **208 tests OK** (86.8 s).
- **Proven vs. Open:**
  - Proven: the editor caps were the cause of the dull signs and the violet
    walls; the fix changes exactly the intended materials and nothing else.
  - Open: the 0.9 scale gate is a fragile threshold (ribbed1 sits at 0.8586,
    just below it) — the durable fix is the converter job dropping ribbed1
    from admission. The 0.5 sign floor is a guard, not a measured optimum.
    Ribbed1's violet *emissive* colour is a converter-side problem (level-wide
    `level_rgb`), not fixed here.

## Root cause

Two editor caps compounded in `SceneBroker.cs` (`RegisterMaterialIfNeeded`,
emission block, formerly ~L1441–1471):

1. **The 0.42 no-whiteout cap applied to everything.** Every glowing surface
   — sign, light panel, or wall — got `emissMult` 0.42 (0.45 for
   sign-keyword textures). The data screens in the start room and the rib
   grid panels therefore sat at `_EmissionColor` 0.42 max: dull, not lit.
2. **The low-saturation `_Color` tint dyed walls violet.** For any glowing
   surface whose emissive hue had saturation < 0.32, the editor set the
   diffuse `_Color` to `emiss × 0.75`. Ribbed1's emissive colour is the
   level-wide average (`level_rgb` [0.3404, 0.3453, 0.4922] → normalised
   (0.69, 0.70, 1.0), saturation 0.31), so the big ribbed walls and all six
   dim variants got diffuse `_Color` [0.527, 0.519, 0.75] — a violet dye
   that made them read muddy purple-grey.

**The prompt's literal wording did not match L1's code reality** (found on
disk, not assumed): `isBacklitSign` is FALSE for the actual L1 sign
materials. The data screens (`dataplogo`, `datascroll`, `datapani`,
`datalogon`) contain no sign keyword, so they went through the low-sat path
at 0.42, not the 0.45 sign branch. The violet-tinted materials
(`om_signs_01b/01c`, `om_signs_ambient_01a/02a`, `tn_sign_decals_01a/b/c`
stock names) are ribbed1-based (`p-she ribbed1`, `p-she ribbed1__dimNN`),
also no sign keyword. A literal `isBacklitSign`-keyed fix would have changed
almost nothing in L1 and failed verification. The fix was therefore
generalised: the bright-emission rule keys on **admitted light fixtures**,
not only on sign-keyword textures (see below).

## The fix (commit `b378676`, on top of `23a3b78`, branch `washout-fix03`)

`OverloadLevelEditor/Export/SceneBroker.cs`, emission block (~L1441–1499
after the edit; +32/−4 lines). Only this file changed in the editor.

- **Scale first.** `emissionScale = GetEmissionScale(matName, lowerName)` moved
  up, before the multiplier is chosen, so the fixture gate can use it.
- **Sign floor.** `if (isBacklitSign) emissionScale = Math.Max(emissionScale, 0.5f)`
  — a backlit sign is meant to be read, so a dim variant can never black it out.
- **Admitted-fixture gate.**
  `isAdmittedFixture = isLightFixture && RoomEmissionAdmits(matName, lowerName) && emissionScale >= 0.9f`
  and `isBrightFixture = isBacklitSign || isAdmittedFixture`.
  In L1 this selects exactly the data screens (scale 1.0) and the rib grid
  panels (`blue grid` 0.9043, `red grid` 0.9273, `orange grid` 1.0,
  `purple grid` 0.98, `bluish grid` 1.0, `energycenter1` 1.0). The scale gate
  is what keeps the big ribbed1 wall (scale 0.8586) and its dim variants
  (0.085–0.39) out: they are admitted, but they are walls, not fixtures.
- **Full emission for bright fixtures.** `emissMult = 1.0f` for
  `isBrightFixture` in BOTH the low-saturation and the chromatic path
  (was 0.42 / 0.45). Forcefields keep their 0.75 chromatic exemption
  (checked first). Everything else keeps the 0.42 cap.
- **Tint gated to fixtures.** The `_Color` tint (`emiss × 0.75`) is now
  applied only when `isAdmittedFixture && !isBacklitSign`. Data screens and
  grids keep their existing tint (unchanged); ribbed1 and its dim variants
  lose the violet dye (`_Color` now white (1, 1, 1)); sign-keyword textures
  keep their true texel colours.

## Verification

New verifier `tools/verify_editor_sign_glow.py` (committed with the fix).
It parses a built `.sp` with the converter's `d3_sp` parser (read-only),
keys materials by `_MainTex` texture name (stock material names are
positional pool slots and shift between builds — never key on them), and
checks `_EmissionColor`, `_Color`, and the `_EMISSION` keyword, last write
wins. `--expect pre` checks the dull baseline; `--expect post` checks the fix.

| Material | PRE (live `.sp`) | POST (new export) |
|---|---|---|
| `dataplogo` | (0.42, 0.4198, 0.4198) | (1.0, 0.9996, 0.9996) |
| `datascroll` | (0.42, 0.42, 0.42) | (1.0, 1.0, 1.0) |
| `datapani` | (0.4195, 0.4195, 0.42) | (0.9987, 0.9988, 1.0) |
| `datalogon` | (0.3244, 0.42, 0.42) | (0.7724, 1.0, 1.0) |
| `blue grid` | (0.0475, 0.1424, 0.3798) | (0.113, 0.3391, 0.9043) — B-dominant |
| `red grid` | (0.3895, 0.0487, 0.0487) | (0.9273, 0.1159, 0.1159) — R-dominant |
| `orange grid` | (0.42, 0.21, 0.0525) | (1.0, 0.5, 0.125) |
| `purple grid` | (0.3087, 0.0514, 0.4116) | (0.735, 0.1225, 0.98) — B-dominant |
| `bluish grid` | (0.2625, 0.315, 0.42) | (0.625, 0.75, 1.0) — B-dominant |
| `energycenter1` | (0.42, 0.4145, 0.0815) | (1.0, 0.987, 0.194) |
| `p-she ribbed1` | (0.2535, 0.2495, 0.3606) | (0.2535, 0.2495, 0.3606) — unchanged |
| ribbed1 `__dim49/50/51/53/54/73` | 0.025–0.162 | identical to PRE — unchanged |
| Violet `_Color` tint holders | 7 (all ribbed1-based) | 0 — gone |

- POST values match the hand-computed predictions to 4 decimal places
  (e.g. blue grid 0.9043 = emiss (0.125, 0.375, 1.0) × 1.0 × 0.9043),
  which confirms the mechanism, not just the direction.
- Data screens kept their grey `_Color` tint (0.75, 0.75, 0.75) — as
  designed (they are admitted fixtures).
- Structural sanity of the POST export: segment structure identical to live
  (op 2/15/8/23 counts 840/840/813/434); all 60 original materials present
  (post-only set empty). The 3 live-only materials (`covertd`, `d_1top`,
  `lev8bluewallsphere64`) are the converter's flame/prop-transform additions,
  which a raw editor export does not produce — expected. The POST `.sp` is
  ~1 MB larger than the live one with fewer commands: raw-export mesh/texture
  payloads vs the converter's post-processed `.sp`; my change alters only a
  handful of fixed-size floats and cannot change size. Not a finding, noted
  for the record.
- Build: `dotnet build OverloadLevelEditor_CS.sln -c Debug`, 0 errors.
  (`--arch x64` is rejected at solution level, NETSDK1134; the plain `-c
  Debug` build is the one that produced the Dec 4 exe.)
- Python editor suite (sanity check; this C# change does not touch it):
  `python -m unittest discover -s tests -q` → **208 tests OK** (86.8 s).
  (`pytest` is not installed in `C:\Python314`; unittest is the runner.)
- NOT done, by design: no deploy, no flight invitation, no push. The
  converter lighting job (parallel, separate repo) owns ribbed1's colour and
  the per-room light floor; this editor fix rides with the next converter
  export, it is not deployed on its own.

## Repo state

- Repo: `D:\OverloadCEditor\OverloadLevelEditor`, branch `washout-fix03`,
  HEAD was `23a3b78` ("FIX-03: sidecar-admitted textures pass the
  glowing-surface gate"). Commit `b378676` adds only
  `OverloadLevelEditor/Export/SceneBroker.cs` (+32/−4) and
  `tools/verify_editor_sign_glow.py` (new). **Not pushed.**
- The working tree was dirty with 19 pre-existing modified files before this
  job (Level.cs MAX_SEGMENTS/MAX_ENTITIES bumps, `.csproj` diffs, etc.).
  Those are untouched and uncommitted; this job's commit contains only its
  own two files. `SceneBroker.cs` was clean before the edit (its diff is
  entirely this fix).
- Report commit follows separately (this file).

## Action split

- **You:** nothing. Do not deploy this on its own — it rides with the next
  converter export (the lighting job), and the flight check for signs/tubes
  comes after that lands.
- **Coding agent:** done. Fix + verifier committed as `b378676`; report
  committed separately; nothing else in the editor touched.
- **Muse:** verify on disk (build, export, PRE/POST numbers above), then fold
  into the lighting-job handoff: the next converter export should show the
  start-door signs and rib grids glowing, ribbed1 walls no longer violet-dyed.
