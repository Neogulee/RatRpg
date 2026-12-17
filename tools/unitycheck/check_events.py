#!/usr/bin/env python3
"""Every game event should be *felt*: seen on screen or heard (notes/game-feel.md, G0).

The Core can emit an event that no screen, toast or sound reacts to — then the player never learns it happened
(e.g. the whole boss-chest draft ran invisibly for a day). This check lists GameEventType members that no file under
Assets/Scripts/Game mentions. Known gaps live in KNOWN below with the backlog item that closes them; a NEW event
with no reaction fails CI. When you wire one up, delete its line here (a stale line only prints a notice).

usage: python3 tools/unitycheck/check_events.py [project_dir]   (default: RatRpg)
"""
import os
import re
import sys

proj = sys.argv[1] if len(sys.argv) > 1 else "RatRpg"
core = os.path.join(proj, "Assets", "Scripts", "Core", "Game.cs")
game_dir = os.path.join(proj, "Assets", "Scripts", "Game")

# event -> why it has no reaction yet (backlog item). Shrink this list; do not grow it without a reason.
KNOWN = {
    "StageCleared": "B G2: flag planted on the strip",
    "ItemEquipped": "B L2: gear popup refresh/flash",
    "ItemSalvaged": "quiet by design (auto salvage is constant)",
    "CartMissed": "quiet by design",
    "FrenzyStarted": "B G2: frenzy glow on the party",
    "EnemyShielded": "drawn from state (shield bar), event unused",
    "HeroPoisoned": "drawn from state (poison tint), event unused",
    "EnemyBurning": "B G2 + C G1: burn flicker on the enemy",
    "MemberJoined": "D: Sfx.PlayRoster(join) ready, wire it; B F2: small toast",
    "MemberAssigned": "D: Sfx.PlayRoster(slot) ready, wire it; B F1: roster menu",
    "PupGrown": "B F2: small toast (pup became a member); D",
    "BoardRefreshed": "B F2: notice board twinkle",
    "BurrowFull": "B F2: full-burrow hint; D",
    "RowChanged": "B F1: front/back row shown in the roster menu; D",
    "MembersMerged": "B F1: merge puff on the roster card; D",
    "ItemRefit": "B L2",
    "ItemRerolled": "B L2",
    "HeirloomReturned": "B L3",
}


def read(p):
    with open(p, encoding="utf-8") as f:
        return f.read()


src = read(core)
m = re.search(r"enum\s+GameEventType\s*\{(.*?)\}", src, re.S)
if not m:
    print("check_events: GameEventType enum not found"); sys.exit(1)
body = re.sub(r"//[^\n]*", "", m.group(1))
events = [t.strip() for t in body.split(",") if t.strip()]

text = ""
for root, _, files in os.walk(game_dir):
    for f in files:
        if f.endswith(".cs"): text += read(os.path.join(root, f)) + "\n"

silent = [e for e in events if not re.search(r"\b" + re.escape(e) + r"\b", text)]
new = [e for e in silent if e not in KNOWN]
stale = [e for e in KNOWN if e in events and e not in silent]
gone = [e for e in KNOWN if e not in events]

for e in stale + gone:
    print(f"check_events: notice — '{e}' is no longer silent/defined; remove it from KNOWN")
print(f"check_events: {len(events)} events, {len(silent)} without a screen/sound reaction ({len(silent) - len(new)} known)")
if new:
    for e in new:
        print(f"check_events: ERROR — GameEventType.{e} has no reaction in Assets/Scripts/Game (show it, play it, or add it to KNOWN with a reason)")
    sys.exit(1)
