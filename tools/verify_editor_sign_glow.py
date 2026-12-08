"""Editor sign-glow verifier (Dec 8, 2026).

Measures material emission in a built .sp, keyed by _MainTex texture name
(stock material names are positional pool slots and shift between builds --
never key on them). Last write wins per property, as the loader executes
the command stream sequentially.

PRE (live Dec 7 .sp, editor cap 0.42):
  data screens (dataplogo/datascroll/datapani/datalogon) _EmissionColor
  max == 0.42; rib grids max 0.38-0.42; ribbed1 dim variants max
  0.025-0.16; violet _Color tint [0.527, 0.519, 0.75] present on
  ribbed1-based materials (om_signs_*/tn_sign_decals_* stock names).
POST (SceneBroker fix: backlit signs + admitted fixtures at 1.0, 0.5
  floor on emissionScale for signs, violet _Color tint skipped for
  non-fixture glowing surfaces):
  data screens + rib grids _EmissionColor max >= 0.75 in their own hue;
  NO material carries _Color ~= [0.527, 0.519, 0.75]; ribbed1 base and
  its dim variants UNCHANGED (still dim -- the converter job owns their
  colour); forcefields unchanged (0.75 path).

Usage (on DarkCort):
  python tools/verify_editor_sign_glow.py <sp_path> [--expect pre|post]
Default expectation is post. Exit 0 on PASS, 1 on FAIL.
"""

import argparse
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
CONVERTER = Path(r"D:\descent3-overload-converter")
sys.path.insert(0, str(CONVERTER / "converters"))

import d3_sp  # noqa: E402  (read-only use of the converter's .sp parser)


# (texture, expected dominant channel or None for achromatic, pre max, post min)
SCREENS = ["dataplogo", "datascroll", "datapani", "datalogon"]
GRIDS = {
    "blue grid": "B",
    "red grid": "R",
    "orange grid": "R",
    "purple grid": "B",
    "bluish grid": "B",
    "energycenter1": "R",
}
# Ribbed1 base + dim variants must NOT change (converter job owns them).
UNCHANGED = [
    "p-she ribbed1",
    "p-she ribbed1__dim49",
    "p-she ribbed1__dim50",
    "p-she ribbed1__dim51",
    "p-she ribbed1__dim53",
    "p-she ribbed1__dim54",
    "p-she ribbed1__dim73",
]
VIOLET_TINT = (0.527, 0.519, 0.75)
CHAN = {"R": 0, "G": 1, "B": 2}


def material_state(sp_path):
    """{tex_lower: {'emiss': (r,g,b)|None, 'color': (r,g,b,a)|None,
    'emissmap': tex|None, 'emiss_kw': bool}} keyed by _MainTex texture."""
    _magic, _ver, _lt, cmds = d3_sp._sp_read_all_commands(str(sp_path))
    tex_name = {}
    for op, _raw, args in cmds:
        if op == 33 and len(args) > 6:
            tex_name[args[0]] = args[6]
    maintex, emissmap, emisscolor, color, emiss_kw = {}, {}, {}, {}, {}
    for op, _raw, args in cmds:
        if len(args) < 2:
            continue
        g = args[0]
        if op == 29 and args[1] == "_MainTex":
            maintex[g] = tex_name.get(args[2], "?")
        elif op == 29 and args[1] == "_EmissionMap":
            emissmap[g] = tex_name.get(args[2], "?")
        elif op == 21 and args[1] == "_EmissionColor":
            emisscolor[g] = tuple(round(float(x), 4) for x in args[2][:3])
        elif op == 21 and args[1] == "_Color":
            color[g] = tuple(round(float(x), 4) for x in args[2][:4])
        elif op == 20 and args[1] == "_EMISSION":
            emiss_kw[g] = True
        elif op == 19 and args[1] == "_EMISSION":
            emiss_kw[g] = False
    state = {}
    for g, tex in maintex.items():
        clean = tex.split(".")[0].lower().strip()
        state[clean] = {
            "emiss": emisscolor.get(g),
            "color": color.get(g),
            "emissmap": emissmap.get(g),
            "emiss_kw": bool(emiss_kw.get(g, False)),
        }
    return state


def close(a, b, tol=0.02):
    return all(abs(float(x) - float(y)) <= tol for x, y in zip(a, b))


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("sp", type=Path)
    ap.add_argument("--expect", choices=["pre", "post"], default="post")
    args = ap.parse_args()
    expect = args.expect

    state = material_state(args.sp)
    failures = []

    def check(label, cond, detail=""):
        print(("PASS " if cond else "FAIL ") + label + ((" -- " + detail) if detail else ""))
        if not cond:
            failures.append(label)

    print(f"== {args.sp} (expect {expect}) ==")
    # --- data screens ---
    for tex in SCREENS:
        s = state.get(tex)
        if s is None:
            check(f"screen {tex} present", False, "missing from .sp")
            continue
        mx = max(s["emiss"]) if s["emiss"] else None
        print(f"  {tex}: emiss={s['emiss']} color={s['color']} kw={s['emiss_kw']}")
        if expect == "pre":
            check(f"screen {tex} dull at 0.42 (PRE)", mx is not None and abs(mx - 0.42) < 0.02,
                  f"max={mx}")
        else:
            check(f"screen {tex} glows >= 0.75 (POST)", mx is not None and mx >= 0.75,
                  f"max={mx}")
            check(f"screen {tex} _EMISSION enabled", s["emiss_kw"])
    # --- rib grids ---
    for tex, dom in GRIDS.items():
        s = state.get(tex)
        if s is None:
            check(f"grid {tex} present", False, "missing from .sp")
            continue
        mx = max(s["emiss"]) if s["emiss"] else None
        dom_ok = (s["emiss"] is not None
                  and s["emiss"].index(max(s["emiss"])) == CHAN[dom])
        print(f"  {tex}: emiss={s['emiss']} color={s['color']} kw={s['emiss_kw']}")
        if expect == "pre":
            check(f"grid {tex} capped dim ~0.42 (PRE)", mx is not None and 0.30 <= mx <= 0.45,
                  f"max={mx}")
        else:
            check(f"grid {tex} glows >= 0.75 (POST)", mx is not None and mx >= 0.75,
                  f"max={mx}")
            check(f"grid {tex} dominant channel {dom}", dom_ok,
                  f"emiss={s['emiss']}")
    # --- ribbed1 + dim variants must not change ---
    for tex in UNCHANGED:
        s = state.get(tex)
        if s is None:
            check(f"unchanged {tex} present", False, "missing from .sp")
            continue
        mx = max(s["emiss"]) if s["emiss"] else None
        print(f"  {tex}: emiss={s['emiss']} color={s['color']}")
        if expect == "pre":
            check(f"unchanged {tex} dim (PRE)", mx is not None and mx <= 0.40,
                  f"max={mx}")
        else:
            check(f"unchanged {tex} still dim, not brightened (POST)",
                  mx is not None and mx <= 0.40, f"max={mx}")
    # --- violet _Color tint ---
    violet_holders = [t for t, s in state.items()
                      if s["color"] is not None and close(s["color"][:3], VIOLET_TINT)]
    print(f"  materials with violet _Color tint {VIOLET_TINT}: {violet_holders}")
    if expect == "pre":
        check("violet tint present on ribbed1 materials (PRE)",
              len(violet_holders) > 0, f"count={len(violet_holders)}")
    else:
        check("no violet _Color tint anywhere (POST)",
              len(violet_holders) == 0, f"holders={violet_holders}")

    print()
    if failures:
        print(f"VERIFY_EDITOR_SIGN_GLOW: FAIL ({len(failures)} failures)")
        for f in failures:
            print("  - " + f)
        sys.exit(1)
    print("VERIFY_EDITOR_SIGN_GLOW: PASS")
    sys.exit(0)


if __name__ == "__main__":
    main()
