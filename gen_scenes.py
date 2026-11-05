# Generates the .tscn scenes for the core-loop test. Re-run after editing the layout tables below.
import math

def rot(yaw=0.0, pitch=0.0):
    cy, sy, cp, sp = math.cos(yaw), math.sin(yaw), math.cos(pitch), math.sin(pitch)
    Ry = [[cy, 0, sy], [0, 1, 0], [-sy, 0, cy]]
    Rx = [[1, 0, 0], [0, cp, -sp], [0, sp, cp]]
    return [[sum(Ry[i][k] * Rx[k][j] for k in range(3)) for j in range(3)] for i in range(3)]

def T(x, y, z, yaw=0.0, pitch=0.0):
    b = rot(yaw, pitch)
    vals = [b[0][0], b[0][1], b[0][2], b[1][0], b[1][1], b[1][2], b[2][0], b[2][1], b[2][2], x, y, z]
    return "Transform3D(" + ", ".join(f"{v:.6g}" for v in vals) + ")"

# "Dark Cloud" world palette from the art sheet (remiris_polarity_look_sheet_v1.png); mirrors PolarityVisuals.cs.
DC = {"basalt": "#2B2D3A", "slate": "#4A4E63", "sintered_stone": "#C9B99A", "old_brass": "#967848",
      "timber": "#6E5A48", "verdigris": "#6E8C80", "lamp_amber": "#E8B060"}
def col(hexv, a=1.0, mul=1.0):
    h = hexv.lstrip("#"); r, g, b = (min(1.0, int(h[i:i+2], 16) / 255 * mul) for i in (0, 2, 4))
    return f"{r:.3f}, {g:.3f}, {b:.3f}, {a}"
H = 72 / 39.37   # capsule height (m)
R = 16 / 39.37   # capsule radius (m)

# ------------------------------------------------------------------ player.tscn
S = "res://scripts/Remiris/"
player = f"""[gd_scene format=3]

[ext_resource type="Script" path="{S}Player/PlayerController.cs" id="1"]
[ext_resource type="Script" path="{S}Player/RemirisCamera.cs" id="2"]
[ext_resource type="Script" path="{S}Characters/HealthComponent.cs" id="3"]
[ext_resource type="Script" path="{S}Characters/StaminaComponent.cs" id="4"]
[ext_resource type="Script" path="{S}Remiris/RemirisEnergy.cs" id="5"]
[ext_resource type="Script" path="{S}Remiris/PolarityCaster.cs" id="6"]
[ext_resource type="Script" path="{S}Combat/StanceCombat.cs" id="7"]
[ext_resource type="Script" path="{S}Movement/ParkourMovement.cs" id="8"]
[ext_resource type="Script" path="{S}Remiris/EmbodiedRemiris.cs" id="9"]
[ext_resource type="Script" path="{S}UI/RemirisHud.cs" id="10"]
[ext_resource type="Script" path="{S}Inventory/InventoryComponent.cs" id="11"]

[sub_resource type="CapsuleShape3D" id="cap"]
radius = {R:.4f}
height = {H:.4f}

[sub_resource type="CapsuleMesh" id="capmesh"]
radius = {R:.4f}
height = {H:.4f}

[sub_resource type="StandardMaterial3D" id="pmat"]
albedo_color = Color({col(DC["lamp_amber"])})

[sub_resource type="BoxMesh" id="visor"]
size = Vector3(0.5, 0.14, 0.18)

[sub_resource type="StandardMaterial3D" id="vmat"]
albedo_color = Color(0.1, 0.1, 0.12, 1)

[node name="Player" type="CharacterBody3D"]
floor_snap_length = 0.25
script = ExtResource("1")

[node name="CollisionShape3D" type="CollisionShape3D" parent="."]
transform = {T(0, H/2, 0)}
shape = SubResource("cap")

[node name="Visual" type="Node3D" parent="."]

[node name="Body" type="MeshInstance3D" parent="Visual"]
transform = {T(0, H/2, 0)}
mesh = SubResource("capmesh")
surface_material_override/0 = SubResource("pmat")

[node name="Visor" type="MeshInstance3D" parent="Visual"]
transform = {T(0, 1.6, -0.33)}
mesh = SubResource("visor")
surface_material_override/0 = SubResource("vmat")

[node name="WeaponPivot" type="Node3D" parent="Visual"]
transform = {T(-0.25, 1.15, -0.1)}

[node name="CameraRig" type="Node3D" parent="."]
transform = {T(0, 1.55, 0)}
script = ExtResource("2")

[node name="SpringArm3D" type="SpringArm3D" parent="CameraRig"]
transform = {T(0.75, 0.3, 0)}
spring_length = 3.5
margin = 0.2

[node name="Camera3D" type="Camera3D" parent="CameraRig/SpringArm3D"]
current = true
fov = 75.0

[node name="HealthComponent" type="Node" parent="."]
script = ExtResource("3")

[node name="StaminaComponent" type="Node" parent="."]
script = ExtResource("4")

[node name="RemirisEnergy" type="Node" parent="."]
script = ExtResource("5")

[node name="PolarityCaster" type="Node" parent="."]
script = ExtResource("6")

[node name="StanceCombat" type="Node" parent="."]
script = ExtResource("7")

[node name="ParkourMovement" type="Node" parent="."]
script = ExtResource("8")

[node name="EmbodiedRemiris" type="Node" parent="."]
script = ExtResource("9")

[node name="InventoryComponent" type="Node" parent="."]
script = ExtResource("11")

[node name="Hud" type="CanvasLayer" parent="."]
script = ExtResource("10")
"""
open("scenes/player.tscn", "w").write(player)

# ------------------------------------------------------------------ dummy.tscn
dummy = f"""[gd_scene format=3]

[ext_resource type="Script" path="{S}World/TrainingDummy.cs" id="1"]
[ext_resource type="Script" path="{S}Characters/HealthComponent.cs" id="2"]
[ext_resource type="Script" path="{S}World/StatusHost.cs" id="3"]

[sub_resource type="CylinderShape3D" id="shape"]
height = 1.8
radius = 0.35

[sub_resource type="CylinderMesh" id="body"]
top_radius = 0.3
bottom_radius = 0.38
height = 1.5

[sub_resource type="SphereMesh" id="head"]
radius = 0.22
height = 0.44

[node name="TrainingDummy" type="RigidBody3D"]
mass = 60.0
script = ExtResource("1")

[node name="CollisionShape3D" type="CollisionShape3D" parent="."]
transform = {T(0, 0.9, 0)}
shape = SubResource("shape")

[node name="Body" type="MeshInstance3D" parent="."]
transform = {T(0, 0.75, 0)}
mesh = SubResource("body")

[node name="Head" type="MeshInstance3D" parent="."]
transform = {T(0, 1.62, 0)}
mesh = SubResource("head")

[node name="HealthComponent" type="Node" parent="."]
script = ExtResource("2")
MaxHealth = 100.0

[node name="Label3D" type="Label3D" parent="."]
transform = {T(0, 2.25, 0)}
billboard = 1
font_size = 48
outline_size = 10
text = "Dummy"

[node name="StatusHost" type="Node" parent="."]
script = ExtResource("3")
Material = 1
LabelHeight = 2.65
Organic = true
"""
open("scenes/dummy.tscn", "w").write(dummy)

MATERIAL = {"Debris": 0, "Timber": 1, "Stone": 2, "Crystal": 3, "Metal": 4}   # enum MaterialKind order

def crate(name, size, mass, color, material="Timber", initial="", label=None, metallic=0.0):
    return f"""[gd_scene format=3]

[ext_resource type="Script" path="{S}World/StatusHost.cs" id="1"]

[sub_resource type="BoxShape3D" id="shape"]
size = Vector3({size}, {size}, {size})

[sub_resource type="BoxMesh" id="mesh"]
size = Vector3({size}, {size}, {size})

[sub_resource type="StandardMaterial3D" id="mat"]
albedo_color = Color({color})
metallic = {metallic}
roughness = {0.35 if metallic else 1.0}

[sub_resource type="PhysicsMaterial" id="phys"]
friction = 0.5

[node name="{name}" type="RigidBody3D"]
mass = {mass}
physics_material_override = SubResource("phys")

[node name="CollisionShape3D" type="CollisionShape3D" parent="."]
shape = SubResource("shape")

[node name="Mesh" type="MeshInstance3D" parent="."]
mesh = SubResource("mesh")
surface_material_override/0 = SubResource("mat")

[node name="Label3D" type="Label3D" parent="."]
transform = {T(0, size/2 + 0.25, 0)}
billboard = 1
font_size = 32
outline_size = 8
text = "{label or f'{mass:g} kg'}"

[node name="StatusHost" type="Node" parent="."]
script = ExtResource("1")
Material = {MATERIAL[material]}
InitialStatuses = "{initial}"
LabelHeight = {size/2 + 0.6:.2f}
"""
open("scenes/crate_light.tscn", "w").write(crate("CrateLight", 0.6, 8.0, col(DC["timber"], mul=1.35)))
open("scenes/crate_heavy.tscn", "w").write(crate("CrateHeavy", 1.0, 40.0, col(DC["timber"])))
open("scenes/crate_oil.tscn", "w").write(crate("CrateOil", 0.6, 8.0, col(DC["timber"], mul=0.8), initial="oil", label="8 kg oiled timber"))
open("scenes/crate_wet.tscn", "w").write(crate("CrateWet", 0.6, 8.0, col(DC["slate"], mul=1.1), initial="wet", label="8 kg wet timber"))

# Metal post: static conductive host for Electrostatic ("walk it down wet metal")
open("scenes/metal_post.tscn", "w").write(f"""[gd_scene format=3]

[ext_resource type="Script" path="{S}World/StatusHost.cs" id="1"]

[sub_resource type="BoxShape3D" id="shape"]
size = Vector3(0.3, 2.6, 0.3)

[sub_resource type="BoxMesh" id="mesh"]
size = Vector3(0.3, 2.6, 0.3)

[sub_resource type="StandardMaterial3D" id="mat"]
albedo_color = Color({col(DC["old_brass"])})
metallic = 0.9
roughness = 0.3

[node name="MetalPost" type="StaticBody3D"]

[node name="CollisionShape3D" type="CollisionShape3D" parent="."]
shape = SubResource("shape")

[node name="Mesh" type="MeshInstance3D" parent="."]
mesh = SubResource("mesh")
surface_material_override/0 = SubResource("mat")

[node name="Label3D" type="Label3D" parent="."]
transform = {T(0, 1.75, 0)}
billboard = 1
font_size = 32
outline_size = 8
text = "metal post"

[node name="StatusHost" type="Node" parent="."]
script = ExtResource("1")
Material = 4
LabelHeight = 1.5
""")

# Crystal conduit: Resonant weld / unbind target (colors set at runtime from PolarityVisuals)
open("scenes/conduit.tscn", "w").write(f"""[gd_scene format=3]

[ext_resource type="Script" path="{S}World/Conduit.cs" id="1"]
[ext_resource type="Script" path="{S}World/StatusHost.cs" id="2"]

[sub_resource type="CylinderShape3D" id="shape"]
height = 2.2
radius = 0.45

[sub_resource type="CylinderMesh" id="crystal"]
top_radius = 0.12
bottom_radius = 0.42
height = 2.2
radial_segments = 6
rings = 1

[sub_resource type="BoxMesh" id="base"]
size = Vector3(1.1, 0.25, 1.1)

[sub_resource type="StandardMaterial3D" id="basemat"]
albedo_color = Color({col(DC["slate"])})

[node name="Conduit" type="StaticBody3D"]
script = ExtResource("1")

[node name="CollisionShape3D" type="CollisionShape3D" parent="."]
transform = {T(0, 1.1, 0)}
shape = SubResource("shape")

[node name="Crystal" type="MeshInstance3D" parent="."]
transform = {T(0, 1.1, 0)}
mesh = SubResource("crystal")

[node name="Base" type="CSGBox3D" parent="."]
transform = {T(0, 0.125, 0)}
size = Vector3(1.1, 0.25, 1.1)
material = SubResource("basemat")

[node name="Light" type="OmniLight3D" parent="."]
transform = {T(0, 1.4, 0)}
omni_range = 5.0

[node name="Label3D" type="Label3D" parent="."]
transform = {T(0, 2.75, 0)}
billboard = 1
font_size = 36
outline_size = 8
text = "Conduit"

[node name="StatusHost" type="Node" parent="."]
script = ExtResource("2")
Material = 3
LabelHeight = 3.2
""")

# ------------------------------------------------------------------ main.tscn (graybox, meters, Y-up)
mats = {
    "floor": col(DC["basalt"], mul=1.25), "wall": col(DC["slate"]), "ledge": col(DC["sintered_stone"]),
    "roof": col(DC["timber"]), "roof2": col(DC["slate"], mul=1.15), "accent": col(DC["verdigris"]),
}
# name, center(x,y,z), size(x,y,z), material
boxes = [
    ("Floor", (0, -0.5, 0), (140, 1, 140), "floor"),
    # Wall-run lane: two long parallel walls (6 m tall, 24 m long), lane centre x = -18
    ("WallRunWallA", (-15, 3, -12), (0.6, 6, 24), "wall"),
    ("WallRunWallB", (-21, 3, -12), (0.6, 6, 24), "wall"),
    # Mantle stairs: 1.5 m rises (< 1.63 m mantle reach)
    ("MantleLedge1_5m", (12, 0.75, -4), (4, 1.5, 3), "ledge"),
    ("MantleLedge3_0m", (12, 1.5, -7), (4, 3.0, 3), "ledge"),
    ("MantleLedge4_5m", (12, 2.25, -10), (4, 4.5, 3), "ledge"),
    # Rooftops
    ("Rooftop1_6m", (18, 3, -10), (8, 6, 8), "roof"),
    ("Rooftop2_7m", (30, 3.5, -10), (8, 7, 8), "roof2"),
    ("RooftopWallRunWall", (34.6, 5, -18), (0.6, 10, 10), "accent"),
    ("Rooftop3_9m", (30, 4.5, -26), (8, 9, 8), "roof"),
    ("Chimney", (28, 9.75, -27), (1.2, 1.5, 1.2), "wall"),
    # Far tower with mantle ledges cut into one face
    ("Tower", (-30, 7.5, -32), (8, 15, 8), "roof2"),
    ("TowerLedgeA", (-30, 0.75, -27.25), (4, 1.5, 1.5), "ledge"),
    ("TowerLedgeB", (-30, 2.25, -27.75), (3, 1.5, 0.5), "ledge"),
    # Low cover / crate stage
    ("LowWall", (-6, 0.5, 1), (6, 1.0, 0.4), "wall"),
    ("Pillar1", (6, 2.5, 6), (1, 5, 1), "wall"),
    ("Pillar2", (-10, 2.5, 10), (1, 5, 1), "wall"),
    # v5 PROTOTYPE temperature test box (west yard): HOT x -34..-28, COLD x -28..-22, z 14..22, low 0.6 m walls
    ("TempBoxWallW", (-34, 0.3, 18), (0.3, 0.6, 8), "ledge"),
    ("TempBoxWallE", (-22, 0.3, 18), (0.3, 0.6, 8), "ledge"),
    ("TempBoxWallN", (-28, 0.3, 22), (12, 0.6, 0.3), "ledge"),
    ("TempBoxWallS1", (-32.75, 0.3, 14), (2.5, 0.6, 0.3), "ledge"),
    ("TempBoxWallS2", (-28, 0.3, 14), (2.0, 0.6, 0.3), "ledge"),
    ("TempBoxWallS3", (-23.25, 0.3, 14), (2.5, 0.6, 0.3), "ledge"),
    ("TempBoxDivider", (-28, 0.3, 19.5), (0.3, 0.6, 5), "ledge"),
    # v5.1 PROTOTYPE climb yard (far west): sprint run-up blocks + a wall-kick shaft
    ("RunUp6m", (-46, 3, -12), (4, 6, 4), "roof"),          # sprint + Space head-on -> runs up and over (6 m = plaza terrace)
    ("RunUp8m", (-52, 4, -12), (4, 8, 4), "roof2"),         # too tall -> runs up 4.5 m then falls back
    ("ShaftWallW", (-62.9, 6, -12), (0.6, 12, 4), "accent"),  # kick shaft: 2.6 m gap between this wall and the 7.5 m block
    ("ShaftRoof7_5m", (-58, 3.75, -12), (4, 7.5, 4), "roof"),
]
dummies = [("DummyA", (-3, 0, -2)), ("DummyB", (0, 0, -3)), ("DummyC", (3, 0, -2)),
           # Polarity yard (east of spawn): two dummies flanking the metal post for Electrostatic arcs
           ("DummyD", (12.5, 0, 13.2)), ("DummyE", (15.5, 0, 13.2))]
# v5: one ALLY dummy (group "ally", starts at 40 HP) for Dawnlight healing
allies = [("AllyDummy", (4.5, 0, 14))]
temp_zones = [("HotZone", True, (-31, 0, 18)), ("ColdZone", False, (-25, 0, 18))]
checkpoints = [("Checkpoint_YardSpawn", (0, 0.05, 8), 0.0), ("Checkpoint_YardElements", (12.5, 0.05, 5), 0.0),
               ("Checkpoint_YardTemperature", (-28, 0.05, 11), math.pi), ("Checkpoint_YardParkour", (-18, 0.05, 2), 0.0),
               ("Checkpoint_YardClimb", (-52, 0.05, 0), 0.0)]
crates = [("CrateLight1", "light", (-6, 0.3, 4)), ("CrateHeavy1", "heavy", (-8, 0.5, 4)),
          ("CrateLight2", "light", (-4.5, 0.3, 4.5)), ("CrateLight3", "light", (-4.5, 0.9, 4.5)),
          ("CrateLightRoof", "light", (18, 6.3, -9)),
          # Polarity yard
          ("CrateTimberYard", "light", (9, 0.3, 10)), ("CrateOilYard", "oil", (7.2, 0.3, 10)), ("CrateWetYard", "wet", (10.5, 0.3, 10)),
          ("CrateGrav1", "light", (8, 0.3, 20)), ("CrateGrav2", "light", (11, 0.3, 20)),
          ("CrateRing", "light", (16.3, 0.3, 8.5))]
yard_static = [("MetalPost", "post", (14, 1.3, 12)), ("Conduit", "conduit", (17.5, 0, 8.5))]
CRATE_RES = {"light": 3, "heavy": 4, "wet": 6, "post": 7, "conduit": 8, "oil": 9}

n_sub = len(mats) + 3
main = f"""[gd_scene format=3]

[ext_resource type="PackedScene" path="res://scenes/player.tscn" id="1"]
[ext_resource type="PackedScene" path="res://scenes/dummy.tscn" id="2"]
[ext_resource type="PackedScene" path="res://scenes/crate_light.tscn" id="3"]
[ext_resource type="PackedScene" path="res://scenes/crate_heavy.tscn" id="4"]
[ext_resource type="Texture2D" path="res://textures/grid_1m.png" id="5"]
[ext_resource type="PackedScene" path="res://scenes/crate_wet.tscn" id="6"]
[ext_resource type="PackedScene" path="res://scenes/metal_post.tscn" id="7"]
[ext_resource type="PackedScene" path="res://scenes/conduit.tscn" id="8"]
[ext_resource type="PackedScene" path="res://scenes/crate_oil.tscn" id="9"]
[ext_resource type="Script" path="{S}World/TemperatureZone.cs" id="10"]

[sub_resource type="ProceduralSkyMaterial" id="skymat"]
sky_top_color = Color({col(DC["slate"])})
sky_horizon_color = Color({col(DC["sintered_stone"], mul=0.8)})
ground_bottom_color = Color({col(DC["basalt"])})
ground_horizon_color = Color({col(DC["sintered_stone"], mul=0.8)})

[sub_resource type="Sky" id="sky"]
sky_material = SubResource("skymat")

[sub_resource type="Environment" id="env"]
background_mode = 2
sky = SubResource("sky")
ambient_light_source = 3
ambient_light_energy = 0.45
tonemap_mode = 2
ssao_enabled = true
"""
for k, c in mats.items():
    main += f"""
[sub_resource type="StandardMaterial3D" id="m_{k}"]
albedo_color = Color({c})
albedo_texture = ExtResource("5")
uv1_triplanar = true
uv1_world_triplanar = true
roughness = 0.9
"""
main += f"""
[node name="Main" type="Node3D"]

[node name="WorldEnvironment" type="WorldEnvironment" parent="."]
environment = SubResource("env")

[node name="Sun" type="DirectionalLight3D" parent="."]
transform = {T(0, 20, 0, yaw=math.radians(-35), pitch=math.radians(-50))}
light_energy = 1.0
light_color = Color({col(DC["sintered_stone"], mul=1.15)})
shadow_enabled = true

[node name="Level" type="Node3D" parent="."]
"""
for name, (x, y, z), (sx, sy, sz), m in boxes:
    main += f"""
[node name="{name}" type="CSGBox3D" parent="Level"]
transform = {T(x, y, z)}
use_collision = true
size = Vector3({sx}, {sy}, {sz})
material = SubResource("m_{m}")
"""
main += '\n[node name="Dummies" type="Node3D" parent="."]\n'
for name, (x, y, z) in dummies:
    main += f'\n[node name="{name}" parent="Dummies" instance=ExtResource("2")]\ntransform = {T(x, y, z)}\n'
for name, (x, y, z) in allies:
    main += f'\n[node name="{name}" parent="Dummies" instance=ExtResource("2")]\ntransform = {T(x, y, z)}\nIsAlly = true\nStartHealth = 40.0\n'
main += '\n[node name="TemperatureBox" type="Node3D" parent="."]\n'
for name, hot, (x, y, z) in temp_zones:
    main += f'\n[node name="{name}" type="Node3D" parent="TemperatureBox"]\ntransform = {T(x, y, z)}\nscript = ExtResource("10")\nHot = {"true" if hot else "false"}\nSize = Vector3(5.6, 3, 7.6)\n'
main += f'''
[node name="TempBoxSign" type="Label3D" parent="TemperatureBox"]
transform = {T(-28, 4.4, 13.6)}
billboard = 1
font_size = 56
outline_size = 12
modulate = Color(1, 0.92, 0.8, 1)
text = "TEMPERATURE TEST BOX\\n(PROTOTYPE)"
'''
main += '\n[node name="Checkpoints" type="Node3D" parent="."]\n'
for name, (x, y, z), yaw in checkpoints:
    main += f'\n[node name="{name}" type="Marker3D" parent="Checkpoints"]\ntransform = {T(x, y, z, yaw=yaw)}\n'
main += '\n[node name="Props" type="Node3D" parent="."]\n'
for name, kind, (x, y, z) in crates:
    main += f'\n[node name="{name}" parent="Props" instance=ExtResource("{CRATE_RES[kind]}")]\ntransform = {T(x, y, z)}\n'
for name, kind, (x, y, z) in yard_static:
    main += f'\n[node name="{name}" parent="Props" instance=ExtResource("{CRATE_RES[kind]}")]\ntransform = {T(x, y, z)}\n'
main += f'''
[node name="YardSign" type="Label3D" parent="Props"]
transform = {T(12.5, 3.4, 7.0)}
billboard = 1
font_size = 72
outline_size = 14
modulate = Color(0.9, 0.95, 1, 1)
text = "ELEMENT YARD"

[node name="ClimbSign" type="Label3D" parent="Props"]
transform = {T(-53, 9.5, -12)}
billboard = 1
font_size = 64
outline_size = 14
modulate = Color(1, 0.95, 0.7, 1)
text = "v5.1 CLIMB YARD (PROTOTYPE)\\nsprint + Space: run up 6 m  |  8 m: fall back  |  shaft: wall kicks"
'''
main += f'\n[node name="Player" parent="." instance=ExtResource("1")]\ntransform = {T(0, 0.05, 8)}\n'
open("scenes/main.tscn", "w").write(main)
print("scenes written")
