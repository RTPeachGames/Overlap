#!/usr/bin/env python3
"""Run the Overlap smoke checks and optional gameplay suites in a disposable copy."""
import argparse
import json
import os
from pathlib import Path
import shutil
import subprocess
import tempfile
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[1]
PROJECT = ROOT / "Overlap"
RIVE = "https://github.com/rive-app/rive-unity.git?path=package#v0.6.1"


def check_packages():
    packages = PROJECT / "Packages"
    direct = json.loads((packages / "manifest.json").read_text())["dependencies"]
    locked = json.loads((packages / "packages-lock.json").read_text())["dependencies"]
    for name, version in direct.items():
        if locked.get(name, {}).get("version") != version or locked[name]["depth"] != 0:
            raise SystemExit(f"Lock mismatch for {name} {version}")
    print(f"{len(direct)} direct package pins match the lock")


def check_results(path):
    if not path.is_file():
        raise SystemExit("Unity wrote no test results. Inspect editor.log")
    run = ET.parse(path).getroot()
    cases = list(run.iter("test-case"))
    for case in cases:
        print(case.get("result"), case.get("fullname"))
    expected = {"OverlapSmoke.BuildScenesResolveInJamOrder", "OverlapSmoke.GameHasBothRoleBindings"}
    if (run.get("result") != "Passed" or not expected.issubset({case.get("fullname") for case in cases})
            or any(case.get("result") != "Passed" for case in cases)):
        raise SystemExit("Missing or non-passing smoke tests. Inspect results.xml")


def gameplay_checks(editor, project, out):
    suites = {
        "EditMode": {"OverlapSmoke", "GridTests", "ControlBufferTests", "RunScoreTests",
                     "ArenaTests", "FocusTests", "SeedSweepTests"},
        "PlayMode": {"SceneControlsTests", "LocalControlsTests"},
    }
    for mode, fixtures in suites.items():
        results, log = out / f"{mode}.xml", out / f"{mode}.log"
        flags = ["-nographics"] if mode == "EditMode" else []
        process = subprocess.run([
            editor, "-batchmode", *flags, "-projectPath", project, "-runTests",
            "-testPlatform", mode, "-testResults", results, "-logFile", log,
        ], env={**os.environ, "OVERLAP_QA_CAPTURE": str(out)})
        if process.returncode or not results.is_file():
            raise SystemExit(f"{mode} exited {process.returncode}. Inspect {log} and {results}")
        run = ET.parse(results).getroot()
        cases = list(run.iter("test-case"))
        missing = fixtures - {case.get("classname") for case in cases}
        failures = [case.get("fullname") for case in cases if case.get("result") != "Passed"]
        if missing or failures or run.get("result") != "Passed":
            raise SystemExit(f"{mode} missing {missing}, non-passing {failures}. Inspect {results}")
        print(f"{mode} passed {len(cases)} cases", flush=True)
    for name in ("narrow.png", "expanded.png"):
        if not (out / name).is_file() or not (out / name).stat().st_size:
            raise SystemExit(f"Missing board capture {name}")


def checked_editor():
    check_packages()
    version = (PROJECT / "ProjectSettings/ProjectVersion.txt").read_text().splitlines()[0].split()[1]
    editor = os.environ.get("U") or f"/Applications/Unity/Hub/Editor/{version}/Unity.app/Contents/MacOS/Unity"
    if not os.access(editor, os.X_OK) or not Path(editor).is_file():
        raise SystemExit(f"Set U to the Unity {version} executable")
    actual = subprocess.check_output([editor, "-version"], text=True).strip()
    if actual != version:
        raise SystemExit(f"Expected Unity {version}, got {actual}")
    print(f"Unity {version}")
    return Path(editor).resolve()


def copy_project(prefix):
    (ROOT / "Temp").mkdir(exist_ok=True)
    out = Path(tempfile.mkdtemp(prefix=prefix, dir=ROOT / "Temp"))
    project = out / "Overlap"
    print(f"Evidence and project copy in {out.relative_to(ROOT)}", flush=True)
    for folder in ("Assets", "Packages", "ProjectSettings"):
        shutil.copytree(PROJECT / folder, project / folder)
    return out, project


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--rive", action="store_true",
                        help="include the pinned Rive runtime in the disposable copy")
    parser.add_argument("--check", action="store_true", help="only check package pins and Editor version")
    parser.add_argument("--gameplay", action="store_true", help="also run Edit Mode and graphics-backed Play Mode")
    args = parser.parse_args()
    editor = checked_editor()
    if args.check:
        return

    out, project = copy_project("smoke-")
    if args.rive:
        manifest = project / "Packages/manifest.json"
        data = json.loads(manifest.read_text())
        data["dependencies"]["app.rive.rive-unity"] = RIVE
        manifest.write_text(json.dumps(data, indent=2) + "\n")

    results = out / "results.xml"
    process = subprocess.run([
        editor, "-batchmode", "-nographics", "-projectPath", project,
        "-runTests", "-testPlatform", "EditMode", "-testFilter", "OverlapSmoke",
        "-testResults", results, "-logFile", out / "editor.log",
    ])
    if process.returncode:
        raise SystemExit(f"Unity exited {process.returncode}. Inspect editor.log and results.xml")
    check_results(results)
    if args.gameplay:
        gameplay_checks(editor, project, out)
    if args.rive:
        lock = json.loads((project / "Packages/packages-lock.json").read_text())
        runtime = lock["dependencies"].get("app.rive.rive-unity", {})
        if runtime.get("hash") != "b2c19c636d5b98af539dcf7abb94c83f280633d4":
            raise SystemExit("Unexpected Rive runtime resolution. Inspect packages-lock.json")
        print("Rive Unity 0.6.1 resolved. Preview still requires a .riv file.")


if __name__ == "__main__":
    main()
