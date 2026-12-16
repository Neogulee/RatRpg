#!/usr/bin/env python3
"""Project-structure checks that need no Unity license.

- the build scene exists, is listed (enabled) in EditorBuildSettings with its real GUID, and matches BuildScript.ScenePath
- the scene YAML is well formed: every object reference points at an object in the file, a MainCamera exists, roots listed
- every asset under Assets/ has a .meta and every .meta has its asset (Unity silently deletes/regenerates otherwise,
  which loses GUIDs and breaks references)
- no two .meta files share a GUID

usage: python3 tools/unitycheck/check_project.py [project_dir]   (default: RatRpg)
"""
import os
import re
import sys

proj = sys.argv[1] if len(sys.argv) > 1 else "RatRpg"
errors = []


def err(msg):
    errors.append(msg)


def read(path):
    with open(path, encoding="utf-8") as f:
        return f.read()


def meta_guid(path):
    m = re.search(r"^guid:\s*([0-9a-f]{32})\s*$", read(path), re.M)
    return m.group(1) if m else None


# --- build scene ---------------------------------------------------------------------------------
build_script = read(os.path.join(proj, "Assets/Editor/BuildScript.cs"))
m = re.search(r'ScenePath\s*=\s*"([^"]+)"', build_script)
scene_rel = m.group(1) if m else None
if not scene_rel:
    err("BuildScript.ScenePath not found")
else:
    scene = os.path.join(proj, scene_rel)
    if not os.path.isfile(scene):
        err(f"build scene {scene_rel} is missing (commit it; BuildScript.EnsureScene only runs inside Unity)")
    elif not os.path.isfile(scene + ".meta"):
        err(f"{scene_rel}.meta is missing")
    else:
        guid = meta_guid(scene + ".meta")
        ebs = read(os.path.join(proj, "ProjectSettings/EditorBuildSettings.asset"))
        entries = re.findall(r"-\s*enabled:\s*(\d)\s*\n\s*path:\s*(\S+)\s*\n\s*guid:\s*([0-9a-f]{32})", ebs)
        match = [e for e in entries if e[1] == scene_rel]
        if not match:
            err(f"{scene_rel} is not in ProjectSettings/EditorBuildSettings.asset")
        elif match[0][0] != "1":
            err(f"{scene_rel} is disabled in EditorBuildSettings")
        elif match[0][2] != guid:
            err(f"EditorBuildSettings guid {match[0][2]} != {scene_rel}.meta guid {guid}")
        if entries and entries[0][1] != scene_rel:
            err(f"{scene_rel} must be the first build scene (index 0), got {entries[0][1]}")

        text = read(scene)
        if not text.startswith("%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n"):
            err(f"{scene_rel}: not a Unity text-serialized scene")
        ids = set(re.findall(r"^--- !u!\d+ &(-?\d+)", text, re.M))
        if not ids:
            err(f"{scene_rel}: no objects")
        for ref in re.findall(r"\{fileID: (-?\d+)\}", text):
            if ref != "0" and ref not in ids:
                err(f"{scene_rel}: reference to missing object fileID {ref}")
        if "m_TagString: MainCamera" not in text or "\nCamera:\n" not in text:
            err(f"{scene_rel}: no MainCamera-tagged Camera")
        roots = re.search(r"SceneRoots:\n(?:.*\n)*?\s*m_Roots:\n((?:\s*- \{fileID: -?\d+\}\n)+)", text)
        if not roots:
            err(f"{scene_rel}: SceneRoots lists no roots")

# --- asset <-> meta pairs --------------------------------------------------------------------------
assets_dir = os.path.join(proj, "Assets")
guids = {}
for root, dirs, files in os.walk(assets_dir):
    dirs[:] = [d for d in dirs if not d.startswith(".") and not d.endswith("~")]
    names = set(files) | set(dirs)
    for name in sorted(names):
        if name.startswith(".") or name.endswith("~"):
            continue
        path = os.path.join(root, name)
        rel = os.path.relpath(path, proj)
        if name.endswith(".meta"):
            target = name[:-5]
            if target not in names:
                err(f"orphan meta (no asset): {rel}")
            g = meta_guid(path)
            if not g:
                err(f"meta without guid: {rel}")
            elif g in guids:
                err(f"duplicate guid {g}: {rel} and {guids[g]}")
            else:
                guids[g] = rel
        elif name + ".meta" not in names:
            err(f"missing meta: {rel}.meta")

if errors:
    for e in errors:
        print("project check: " + e)
    sys.exit(1)
print(f"project check: ok (build scene {scene_rel}, {len(guids)} metas)")
