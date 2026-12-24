#!/usr/bin/env python3
"""Make the tuning page that ships next to craft.cfg.

    python3 tools/tuning-page/make.py OUT.html

Puts two things from this copy of the game into page.html: tuning/craft.cfg (the "original"
numbers the page compares with and can go back to) and the limits that the *Tuning.cs files
enforce, so neither can fall out of step with the game.
"""
import json
import pathlib
import re
import sys

ROOT = pathlib.Path(__file__).resolve().parents[2]
NUM = r"(-?\d+(?:\.\d+)?)f?"


def limits():
    found = {}
    for source in sorted((ROOT / "src/vehicle").glob("*Tuning.cs")):
        text = source.read_text(encoding="utf-8")
        default = re.search(r'string section = "(\w+)"', text)
        for line in text.splitlines():
            got = re.search(r'Get\((?:file, "(\w+)", )?"(\w+)", ', line)
            if not got:
                continue
            section = got[1] or (default and default[1])
            low = high = None
            if m := re.search(r"Mathf\.Max\(" + NUM + r", (?:CraftTuning\.)?Get\(", line):
                low = float(m[1])
            elif "Mathf.Clamp(" in line:
                if m := re.search(r", " + NUM + r", " + NUM + r"\)", line):
                    low, high = float(m[1]), float(m[2])
                elif m := re.search(r", " + NUM + r"\)+;", line):
                    high = float(m[1])
            if low is not None or high is not None:
                found[f"{section}|{got[2]}"] = [low, high]
    return found


def main(out):
    page = (ROOT / "tools/tuning-page/page.html").read_text(encoding="utf-8")
    config = (ROOT / "tuning/craft.cfg").read_text(encoding="utf-8")
    if "</script" in config.lower():
        sys.exit("craft.cfg holds </script, which would break the page")
    found = limits()
    if "boost|charge_time_1" not in found or "energy|boost_time" not in found:
        sys.exit("Could not find the limits in src/vehicle/*Tuning.cs; has their layout changed?")
    page = page.replace("@@ORIGINAL@@", "\n" + config).replace("@@LIMITS@@", json.dumps(found))
    pathlib.Path(out).write_text(page, encoding="utf-8", newline="\n")
    print(f"tuning page: {out} ({len(found)} limits)")


if __name__ == "__main__":
    main(sys.argv[1])
