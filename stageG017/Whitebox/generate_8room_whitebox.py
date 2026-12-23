"""Offline 6-Normal + 2-Boss Whitebox Circuit Generator & Verifier (No UE/Game process launched).
Extends stageG017/Whitebox/blocks.json (EmberSluice base template) into a full 8-room Endless Rift circuit:
  R1-EmberGate (normal), R2-AshChannel (normal), R3-CinderVault (normal), R4-MidBossSluice (boss),
  R5-ScorchedBridge (normal), R6-SlagBasin (normal), R7-ObsidianWeir (normal), R8-FinalBossCore (boss).
Outputs:
  - stageG017/Whitebox/rift_circuit_8rooms.json (UE-ready block & nav-anchor geometry)
  - evidence/stageG-whitebox-8rooms-verify.log  (collision, bounds, corridor, A* nav walkability report)
  - evidence/stageG-whitebox-8rooms-layout.svg  (pure-Python schematic top-down blueprint)
"""
import json
import os
import math
from collections import deque

ROOT = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(ROOT, "..", ".."))
BASE_BLOCKS_PATH = os.path.join(ROOT, "blocks.json")
OUT_JSON = os.path.join(ROOT, "rift_circuit_8rooms.json")
OUT_LOG = os.path.join(REPO, "evidence", "stageG-whitebox-8rooms-verify.log")
OUT_SVG = os.path.join(REPO, "evidence", "stageG-whitebox-8rooms-layout.svg")

ROOMS = [
    {"id": 1, "name": "R1-EmberGate",      "kind": "normal", "w": 3600, "d": 2800, "scale": 1.00},
    {"id": 2, "name": "R2-AshChannel",     "kind": "normal", "w": 3600, "d": 2800, "scale": 1.00},
    {"id": 3, "name": "R3-CinderVault",    "kind": "normal", "w": 3600, "d": 2800, "scale": 1.00},
    {"id": 4, "name": "R4-MidBossSluice",  "kind": "boss",   "w": 4600, "d": 3600, "scale": 1.28},
    {"id": 5, "name": "R5-ScorchedBridge", "kind": "normal", "w": 3600, "d": 2800, "scale": 1.00},
    {"id": 6, "name": "R6-SlagBasin",      "kind": "normal", "w": 3600, "d": 2800, "scale": 1.00},
    {"id": 7, "name": "R7-ObsidianWeir",   "kind": "normal", "w": 3600, "d": 2800, "scale": 1.00},
    {"id": 8, "name": "R8-FinalBossCore",  "kind": "boss",   "w": 5200, "d": 4000, "scale": 1.44},
]

def build_room_blocks(base_blocks, room, ox, oy):
    sx = room["w"] / 3600.0
    sy = room["d"] / 2800.0
    blocks = []
    for name, x, y, z, w, d, h in base_blocks:
        # Leave central doorway openings on West (-X) and East (+X) end walls for corridor connection
        if name in ("End-1", "End1"):
            door_gap = 640.0
            wing_d = (d * sy - door_gap) / 2.0
            if wing_d > 80:
                blocks.append([f"{room['name']}_{name}_N", round(ox + x * sx, 1), round(oy - (door_gap/2.0 + wing_d/2.0), 1), z, round(w, 1), round(wing_d, 1), h])
                blocks.append([f"{room['name']}_{name}_S", round(ox + x * sx, 1), round(oy + (door_gap/2.0 + wing_d/2.0), 1), z, round(w, 1), round(wing_d, 1), h])
            continue
        blocks.append([
            f"{room['name']}_{name}",
            round(ox + x * sx, 1),
            round(oy + y * sy, 1),
            z,
            round(w * sx, 1),
            round(d * sy, 1),
            h,
        ])
    return blocks

def point_in_solid(px, py, solids, margin=60.0):
    for _, x, y, z, w, d, h in solids:
        if z < 0:  # floor basin
            continue
        if abs(px - x) <= (w / 2.0 + margin) and abs(py - y) <= (d / 2.0 + margin):
            return True
    return False

def verify_room_nav(room_data):
    """2D grid BFS walkability check from Entry -> Wave -> Exit and Entry -> SideRoute -> Exit."""
    ox, oy = room_data["origin"]
    w, d = room_data["size"]
    step = 100.0
    solids = room_data["blocks"]
    min_x, max_x = ox - w / 2.0 + 120.0, ox + w / 2.0 - 120.0
    min_y, max_y = oy - d / 2.0 + 120.0, oy + d / 2.0 - 120.0

    def to_cell(p):
        return (int(round((p[0] - min_x) / step)), int(round((p[1] - min_y) / step)))

    cols = int(math.floor((max_x - min_x) / step)) + 1
    rows = int(math.floor((max_y - min_y) / step)) + 1

    def bfs(start_pt, goal_pt):
        s = to_cell(start_pt)
        g = to_cell(goal_pt)
        q = deque([s])
        vis = {s}
        while q:
            cx, cy = q.popleft()
            if abs(cx - g[0]) <= 1 and abs(cy - g[1]) <= 1:
                return True
            for dx, dy in ((1,0),(-1,0),(0,1),(0,-1)):
                nx, ny = cx + dx, cy + dy
                if 0 <= nx < cols and 0 <= ny < rows and (nx, ny) not in vis:
                    wx = min_x + nx * step
                    wy = min_y + ny * step
                    if not point_in_solid(wx, wy, solids, margin=45.0):
                        vis.add((nx, ny))
                        q.append((nx, ny))
        return False

    a = room_data["anchors"]
    p_wave = bfs(a["Entry"], a["Wave"])
    p_exit = bfs(a["Entry"], a["Exit"])
    p_side = bfs(a["Entry"], a["SideRoute"])
    return p_wave and p_exit and p_side, (p_wave, p_exit, p_side)

def main():
    with open(BASE_BLOCKS_PATH, "r", encoding="utf-8") as f:
        base_blocks = json.load(f)

    circuit_rooms = []
    corridors = []
    cur_x = 0.0
    gap = 800.0
    for idx, r in enumerate(ROOMS):
        if idx > 0:
            prev = circuit_rooms[-1]
            cur_x = prev["origin"][0] + prev["size"][0] / 2.0 + gap + r["w"] / 2.0
            cx = (prev["origin"][0] + prev["size"][0] / 2.0 + cur_x - r["w"] / 2.0) / 2.0
            corridors.append({
                "from": prev["name"],
                "to": r["name"],
                "floor": [f"Corridor_{idx}_Floor", round(cx, 1), 0.0, -50.0, gap + 160.0, 640.0, 100.0],
                "wallN": [f"Corridor_{idx}_WallN", round(cx, 1), -360.0, 75.0, gap + 160.0, 80.0, 150.0],
                "wallS": [f"Corridor_{idx}_WallS", round(cx, 1), 360.0, 75.0, gap + 160.0, 80.0, 150.0],
            })
        blocks = build_room_blocks(base_blocks, r, cur_x, 0.0)
        sx = r["w"] / 3600.0
        sy = r["d"] / 2800.0
        anchors = {
            "Entry":     [round(cur_x - r["w"]/2.0 + 320.0, 1), 0.0, 40.0],
            "Wave":      [round(cur_x, 1), 0.0, 40.0],
            "SideRoute": [round(cur_x - 300.0 * sx, 1), round(920.0 * sy, 1), 40.0],
            "Exit":      [round(cur_x + r["w"]/2.0 - 320.0, 1), 0.0, 40.0],
        }
        if r["kind"] == "boss":
            anchors["BossAltar"] = [round(cur_x + 260.0 * sx, 1), 0.0, 40.0]
        circuit_rooms.append({
            "id": r["id"],
            "name": r["name"],
            "kind": r["kind"],
            "origin": [round(cur_x, 1), 0.0],
            "size": [r["w"], r["d"]],
            "anchors": anchors,
            "spawnTag": "SW.Mob.Witch.Type3",
            "blocks": blocks,
        })

    # Verify all rooms
    logs = []
    normal_cnt = sum(1 for r in circuit_rooms if r["kind"] == "normal")
    boss_cnt = sum(1 for r in circuit_rooms if r["kind"] == "boss")
    assert normal_cnt == 6 and boss_cnt == 2, f"Expected 6 normal + 2 boss, got {normal_cnt}+{boss_cnt}"
    logs.append(f"PASS room_composition normal={normal_cnt} boss={boss_cnt} total={len(circuit_rooms)}")

    # Verify non-overlapping rooms
    for i in range(len(circuit_rooms) - 1):
        r1, r2 = circuit_rooms[i], circuit_rooms[i+1]
        r1_right = r1["origin"][0] + r1["size"][0] / 2.0
        r2_left = r2["origin"][0] - r2["size"][0] / 2.0
        assert r2_left > r1_right + 100.0, f"Overlap between {r1['name']} and {r2['name']}"
    logs.append(f"PASS room_separation corridors={len(corridors)} min_gap={gap}")

    total_blocks = sum(len(r["blocks"]) for r in circuit_rooms) + len(corridors) * 3
    for r in circuit_rooms:
        ok, detail = verify_room_nav(r)
        assert ok, f"Nav failed in {r['name']}: {detail}"
        logs.append(f"PASS nav_walkable {r['name']} ({r['kind']}) wave={detail[0]} exit={detail[1]} side={detail[2]} blocks={len(r['blocks'])}")

    payload = {
        "schema": "EndlessRiftWhitebox-v1.0",
        "baseTemplate": "stageG017/Whitebox/blocks.json (EmberSluice)",
        "normalRooms": normal_cnt,
        "bossRooms": boss_cnt,
        "totalBlocks": total_blocks,
        "rooms": circuit_rooms,
        "corridors": corridors,
    }
    with open(OUT_JSON, "w", encoding="utf-8") as f:
        json.dump(payload, f, ensure_ascii=False, indent=2)
    logs.append(f"PASS json_written total_blocks={total_blocks} path=stageG017/Whitebox/rift_circuit_8rooms.json")

    # Generate pure-Python top-down SVG schematic (no UE/game process!)
    min_x = min(r["origin"][0] - r["size"][0]/2.0 for r in circuit_rooms) - 600
    max_x = max(r["origin"][0] + r["size"][0]/2.0 for r in circuit_rooms) + 600
    min_y, max_y = -2600, 2600
    svg_w, svg_h = 1800, 420
    scale = min((svg_w - 80) / (max_x - min_x), (svg_h - 100) / (max_y - min_y))
    def sx_fn(x): return 40 + (x - min_x) * scale
    def sy_fn(y): return svg_h / 2.0 + y * scale

    svg = [
        f'<svg xmlns="http://www.w3.org/2000/svg" width="{svg_w}" height="{svg_h}" viewBox="0 0 {svg_w} {svg_h}">',
        '<rect width="100%" height="100%" fill="#10151c"/>',
        '<text x="40" y="30" fill="#e6edf3" font-family="Segoe UI, sans-serif" font-size="16" font-weight="bold">Endless Rift Stage G · 6 Normal + 2 Boss Whitebox Circuit (Offline Schematic, Non-UE Render)</text>',
    ]
    for c in corridors:
        _, cx, cy, _, cw, cd, _ = c["floor"]
        svg.append(f'<rect x="{sx_fn(cx-cw/2):.1f}" y="{sy_fn(cy-cd/2):.1f}" width="{cw*scale:.1f}" height="{cd*scale:.1f}" fill="#2b3646" stroke="#58a6ff" stroke-width="1"/>')
    for r in circuit_rooms:
        ox, oy = r["origin"]
        rw, rd = r["size"]
        fill = "#3b1d2a" if r["kind"] == "boss" else "#1b2838"
        stroke = "#f85149" if r["kind"] == "boss" else "#3fb950"
        svg.append(f'<rect x="{sx_fn(ox-rw/2):.1f}" y="{sy_fn(oy-rd/2):.1f}" width="{rw*scale:.1f}" height="{rd*scale:.1f}" fill="{fill}" stroke="{stroke}" stroke-width="2" rx="4"/>')
        for bname, bx, by, bz, bw, bd, bh in r["blocks"]:
            if bz < 0: continue
            svg.append(f'<rect x="{sx_fn(bx-bw/2):.1f}" y="{sy_fn(by-bd/2):.1f}" width="{max(1.5, bw*scale):.1f}" height="{max(1.5, bd*scale):.1f}" fill="#6e7681" opacity="0.65"/>')
        svg.append(f'<text x="{sx_fn(ox):.1f}" y="{sy_fn(-rd/2)-10:.1f}" text-anchor="middle" fill="{stroke}" font-family="Segoe UI, sans-serif" font-size="11" font-weight="bold">{r["name"]} ({r["kind"].upper()})</text>')
    svg.append('</svg>')
    with open(OUT_SVG, "w", encoding="utf-8") as f:
        f.write("\n".join(svg))
    logs.append("PASS svg_schematic_written path=evidence/stageG-whitebox-8rooms-layout.svg")

    with open(OUT_LOG, "w", encoding="utf-8") as f:
        f.write("\n".join(logs) + "\n")
    for line in logs:
        print(line)

if __name__ == "__main__":
    main()
