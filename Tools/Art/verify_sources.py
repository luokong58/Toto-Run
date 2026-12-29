"""Read-only .blend and FBX round trip check for Blender 4.5 LTS (V2.4 — all 15 pairs)."""
import bpy
from pathlib import Path
import hashlib

root = Path(__file__).resolve().parents[2]
output = [
    "Blender " + bpy.app.version_string,
    "Checking mesh names, vertices, polygon counts, UV, bones, weights, shape keys and actions across all 15 pairs.",
]

toto_motions = set(
    "Idle Run Sprint Jump Fall Land Slide Hit Celebrate Death Walk Jog TurnLeft TurnRight Interact LookAround PhotoPose "
    "Badm_Idle Badm_MoveFwd Badm_MoveBack Badm_MoveLeft Badm_MoveRight Badm_StartDash Badm_Stop Badm_Lunge "
    "Badm_Serve Badm_Forehand Badm_Backhand Badm_Clear Badm_Lift Badm_Drop Badm_Smash Badm_NetKill Badm_Recover "
    "HQ_Idle HQ_Stance HQ_StepFwd HQ_StepBack HQ_LightPunch1 HQ_LightPunch2 HQ_HeavyPunch HQ_PalmStrike "
    "HQ_Block HQ_Dodge HQ_ComboFinisher HQ_Hit HQ_Knockback HQ_Recover HQ_Victory "
    "Pilot_WalkToPlane Pilot_Board Pilot_SeatedIdle Pilot_OperateInstruments Pilot_ControlYoke Pilot_Celebrate Pilot_Disembark "
    "Police_PatrolIdle Police_Salute Police_Investigate Police_AimFire Police_TackleArrest Police_Victory".split()
)
assert len(toto_motions) == 62, len(toto_motions)

boss_motions = set(
    "Boss_Idle Boss_Patrol Boss_Detect Boss_Approach Boss_WarnSwipe Boss_Swipe Boss_WarnHeavy Boss_HeavySlam "
    "Boss_WarnCharge Boss_Charge Boss_WarnStomp Boss_Stomp Boss_Combo Boss_Block Boss_Stun Boss_Hit Boss_Defeated".split()
)
assert len(boss_motions) == 17, len(boss_motions)

npc_motions = set(
    "NPC_Idle NPC_Patrol NPC_Alert NPC_Escape NPC_Stagger NPC_Surrender NPC_Arrested NPC_CivilianWave".split()
)
assert len(npc_motions) == 8, len(npc_motions)

humanoid_17_bones = {
    "Hips", "Spine", "Chest", "Neck", "Head",
    "LeftArm", "LeftForearm", "LeftHand", "LeftUpperLeg", "LeftLowerLeg", "LeftFoot",
    "RightArm", "RightForearm", "RightHand", "RightUpperLeg", "RightLowerLeg", "RightFoot",
}

minotaur_bones = {
    "Hips", "Spine", "Chest", "Neck", "Head", "Jaw", "Tail1", "Tail2",
    "LeftShoulder", "LeftArm", "LeftForearm", "LeftHand", "LeftUpperLeg", "LeftLowerLeg", "LeftFoot",
    "RightShoulder", "RightArm", "RightForearm", "RightHand", "RightUpperLeg", "RightLowerLeg", "RightFoot",
}

expected_static_meshes = {
    "BadmintonArena": {"Badm_CourtFloor", "Badm_NetAssembly", "Badm_StadiumHall", "Badm_Racket", "Badm_Shuttlecock"},
    "HongQuanArena": {"HQ_ArenaPlatform", "HQ_PerimeterRing", "HQ_PagodaBackdrop"},
    "TrainerAircraft": {
        "Aircraft_Fuselage", "Aircraft_CanopyGlass", "Aircraft_CockpitInterior",
        "Aircraft_ControlYoke", "Aircraft_Propeller", "Aircraft_LandingGear",
        "Aircraft_Jetliner", "Aircraft_AirportWorld", "Aircraft_SkyRing",
    },
    "CareerGear": {
        "Gear_PilotSunglasses", "Gear_PilotCap", "Gear_PilotEpaulettes",
        "Gear_PoliceCap", "Gear_PoliceBadgeBelt", "Gear_PoliceBlaster",
        "Prop_Handcuffs", "Prop_EvidenceBriefcase", "Prop_EvidenceClue",
        "Prop_FlightPortalPlane", "Prop_PolicePortalBadge",
    },
}


def inspect(name, imported):
    objects = [o for o in bpy.context.scene.objects if o.type == 'MESH']
    counts = {o.name: (len(o.data.vertices), len(o.data.polygons)) for o in objects}
    assert len(counts) == len(objects) and all(o.data.uv_layers.active for o in objects), (name, list(counts))
    if name in expected_static_meshes:
        assert expected_static_meshes[name] == set(counts.keys()), (name, set(counts.keys()))
    if name == "Toto":
        rigs = [o for o in bpy.context.scene.objects if o.type == "ARMATURE"]
        assert len(rigs) == 1 and len(rigs[0].data.bones) == 17
        bones = set(rigs[0].data.bones.keys())
        assert bones == humanoid_17_bones, (bones - humanoid_17_bones, humanoid_17_bones - bones)
        assert set(counts.keys()) == {"Portrait", "Expression", "Uniform"}, set(counts.keys())
        for o in objects:
            assert o.find_armature() == rigs[0]
            assert all(abs(1 - sum(g.weight for g in v.groups if o.vertex_groups[g.group].name in bones)) < 0.001 for v in o.data.vertices), o.name
        shapes = {k.name.split('.')[-1] for o in objects if o.data.shape_keys for k in o.data.shape_keys.key_blocks[1:]}
        assert {"Happy", "Surprise", "Tired", "Hit", "Celebrate", "Blink"} <= shapes, shapes
        actions = {a.name.split('|')[-1] for a in bpy.data.actions}
        missing = toto_motions - actions
        assert not missing, f"Missing Toto actions ({'FBX' if imported else 'blend'}): {sorted(missing)}"
        output.append(f"  Rig PASS: {len(bones)} bones, {len(objects)} skinned meshes, {len(shapes)} shapes, {len(toto_motions)} motions ({'FBX' if imported else 'blend'})")
    elif name == "Minotaur":
        rigs = [o for o in bpy.context.scene.objects if o.type == "ARMATURE"]
        assert len(rigs) == 1, len(rigs)
        bones = set(rigs[0].data.bones.keys())
        assert bones == minotaur_bones, (bones - minotaur_bones, minotaur_bones - bones)
        assert set(counts.keys()) == {"Minotaur_Body", "Minotaur_Head", "Minotaur_Armor"}, set(counts.keys())
        for o in objects:
            assert o.find_armature() == rigs[0], o.name
            assert all(abs(1 - sum(g.weight for g in v.groups if o.vertex_groups[g.group].name in bones)) < 0.001 for v in o.data.vertices), o.name
        actions = {a.name.split('|')[-1] for a in bpy.data.actions}
        missing = boss_motions - actions
        assert not missing, f"Missing Minotaur actions ({'FBX' if imported else 'blend'}): {sorted(missing)}"
        output.append(f"  Rig PASS: {len(bones)} bones, {len(objects)} skinned meshes, {len(boss_motions)} Boss motions ({'FBX' if imported else 'blend'})")
    elif name == "SuspectNPC":
        rigs = [o for o in bpy.context.scene.objects if o.type == "ARMATURE"]
        assert len(rigs) == 1 and len(rigs[0].data.bones) == 17, len(rigs)
        bones = set(rigs[0].data.bones.keys())
        assert bones == humanoid_17_bones, (bones - humanoid_17_bones, humanoid_17_bones - bones)
        assert set(counts.keys()) == {"NPC_Body", "NPC_Head", "NPC_MaskHat"}, set(counts.keys())
        for o in objects:
            assert o.find_armature() == rigs[0], o.name
            assert all(abs(1 - sum(g.weight for g in v.groups if o.vertex_groups[g.group].name in bones)) < 0.001 for v in o.data.vertices), o.name
        actions = {a.name.split('|')[-1] for a in bpy.data.actions}
        missing = npc_motions - actions
        assert not missing, f"Missing SuspectNPC actions ({'FBX' if imported else 'blend'}): {sorted(missing)}"
        output.append(f"  Rig PASS: {len(bones)} bones, {len(objects)} skinned meshes, {len(npc_motions)} NPC motions ({'FBX' if imported else 'blend'})")
    return counts


pairs = [
    ("Toto", "Assets/_Toto/Art/Toto.fbx"),
    ("CampusKit", "Assets/_Toto/Art/CampusKit.fbx"),
    ("Haizhu", "Assets/_Toto/Art/Haizhu.fbx"),
    ("JiedongNo1", "Assets/_Toto/Art/Environment/JiedongNo1/JiedongNo1.fbx"),
    ("GDPolice_Jiahe", "Assets/_Toto/Art/Environment/GDPolice_Jiahe/GDPolice_Jiahe.fbx"),
    ("GDPolice_Binjiang", "Assets/_Toto/Art/Environment/GDPolice_Binjiang/GDPolice_Binjiang.fbx"),
    ("JieyangZhenli", "Assets/_Toto/Art/Environment/JieyangZhenli/JieyangZhenli.fbx"),
    ("PuningChaosShi", "Assets/_Toto/Art/Environment/PuningChaosShi/PuningChaosShi.fbx"),
    ("ZhongkaiBaiyun", "Assets/_Toto/Art/Environment/ZhongkaiBaiyun/ZhongkaiBaiyun.fbx"),
    ("BadmintonArena", "Assets/_Toto/Art/Badminton/BadmintonArena.fbx"),
    ("Minotaur", "Assets/_Toto/Art/HongQuan/Minotaur.fbx"),
    ("HongQuanArena", "Assets/_Toto/Art/HongQuan/HongQuanArena.fbx"),
    ("TrainerAircraft", "Assets/_Toto/Art/Pilot/TrainerAircraft.fbx"),
    ("CareerGear", "Assets/_Toto/Art/Careers/CareerGear.fbx"),
    ("SuspectNPC", "Assets/_Toto/Art/Police/SuspectNPC.fbx"),
]

animated_names = {"Toto", "Minotaur", "SuspectNPC"}

for name, fbx_rel in pairs:
    src = root / "ArtSource" / (name + ".blend")
    dest = root / fbx_rel
    assert src.exists(), f"Missing .blend: {src}"
    assert dest.exists(), f"Missing .fbx: {dest}"
    bpy.ops.wm.open_mainfile(filepath=str(src), load_ui=False)
    initial = inspect(name, False)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(dest), use_anim=(name in animated_names))
    final = inspect(name, True)
    assert initial == final, (name, set(initial.items()) - set(final.items()), set(final.items()) - set(initial.items()))
    output.append(f"{name} PASS: {len(initial)} mesh objects. Names, vertex and polygon counts agree. Both files have UV layers.")
    for f in (src, dest):
        output.append(hashlib.sha256(f.read_bytes()).hexdigest() + "  " + f.relative_to(root).as_posix())
    for obj, (verts, polys) in sorted(initial.items()):
        output.append(f"  {obj} vertices={verts}, polygons={polys}")

qa = root / 'docs/QA'
qa.mkdir(exist_ok=True, parents=True)
(qa / 'SourceChecks.txt').write_text('\n'.join(output) + '\n', encoding='utf8')
print(f"Verified all {len(pairs)}/{len(pairs)} source and FBX pairs PASS.")
