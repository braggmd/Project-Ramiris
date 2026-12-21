extends SceneTree
# Ramiris (DRAFT, art thread): in-engine check of the proxy set. Loads every imported .glb under res://art/models,
# checks the toon swap, animations and puppet threads, writes a report, and renders stills and turntables.
# Run (needs a display for rendering): xvfb-run godot --path . --rendering-driver opengl3 --script res://tools/check_proxies.gd
const OUT := "user://check"
const BG := Color("1c1e2a")
var report := []
var cam: Camera3D
var holder: Node3D

func _init() -> void:
	DirAccess.make_dir_recursive_absolute(OUT)
	_stage()
	call_deferred("_run")

func _stage() -> void:
	var env := Environment.new()
	env.background_mode = Environment.BG_COLOR
	env.background_color = BG
	env.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	env.ambient_light_color = Color("3a3448")
	env.ambient_light_energy = 0.6
	var we := WorldEnvironment.new(); we.environment = env; root.add_child(we)
	var sun := DirectionalLight3D.new(); sun.light_color = Color("fff1dc"); sun.light_energy = 1.2
	sun.look_at_from_position(Vector3(-0.45, 0.75, 0.5) * 10.0, Vector3.ZERO, Vector3.UP); root.add_child(sun)
	cam = Camera3D.new(); cam.fov = 35; root.add_child(cam); cam.current = true
	holder = Node3D.new(); root.add_child(holder)

func _files(dir: String, out: Array) -> void:
	var d := DirAccess.open(dir)
	for f in d.get_files():
		if f.ends_with(".glb"): out.append(dir + "/" + f)
	for s in d.get_directories(): _files(dir + "/" + s, out)

func _meshes(n: Node, out: Array) -> void:
	if n is MeshInstance3D: out.append(n)
	for c in n.get_children(): _meshes(c, out)

func _aabb(n: Node3D) -> AABB:
	var ms := []; _meshes(n, ms); var box := AABB(); var first := true
	for m in ms:
		var mi := m as MeshInstance3D
		var b: AABB = mi.global_transform * mi.get_aabb()
		box = b if first else box.merge(b); first = false
	return box

func _frame(box: AABB, yaw_deg: float, pitch_deg := 12.0) -> void:
	var c := box.get_center(); var r := box.size.length() * 0.5
	var dist := r / tan(deg_to_rad(cam.fov * 0.5)) * 1.05
	var dir := Vector3(sin(deg_to_rad(yaw_deg)) * cos(deg_to_rad(pitch_deg)), sin(deg_to_rad(pitch_deg)), cos(deg_to_rad(yaw_deg)) * cos(deg_to_rad(pitch_deg)))
	cam.look_at_from_position(c + dir * dist, c, Vector3.UP)

func _shot(path: String) -> void:
	await process_frame; await process_frame; await RenderingServer.frame_post_draw
	root.get_viewport().get_texture().get_image().save_png(path)

func _run() -> void:
	root.size = Vector2i(480, 480)
	var files := []; _files("res://art/models", files); files.sort()
	var totals := {"files": 0, "ok": 0, "toon": 0, "other": 0, "anims": 0}
	for f: String in files:
		totals.files += 1
		var ps: PackedScene = load(f)
		if ps == null:
			report.append("FAIL load " + f); continue
		var inst := ps.instantiate() as Node3D
		holder.add_child(inst)
		var ms := []; _meshes(inst, ms); var toon := 0; var other := []
		for m in ms:
			var mi := m as MeshInstance3D
			for i in mi.mesh.get_surface_count():
				var mat: Material = mi.mesh.surface_get_material(i)
				if mat is ShaderMaterial and (mat as ShaderMaterial).shader.resource_path.ends_with("toon_band.gdshader"): toon += 1
				else: other.append(str(mat.resource_name) if mat else "<none>")
		var ap := inst.find_child("AnimationPlayer", true, false) as AnimationPlayer
		var n_anim := ap.get_animation_list().size() if ap else 0
		var threads := inst.find_children("thread_*", "", true, false).size()
		totals.toon += toon; totals.other += other.size(); totals.anims += n_anim
		var line := "%s meshes=%d toon=%d other=%d anims=%d" % [f.trim_prefix("res://art/models/"), ms.size(), toon, other.size(), n_anim]
		if threads: line += " threads=%d" % threads
		if other.size(): line += " OTHER:" + ",".join(PackedStringArray(other.slice(0, 4)))
		report.append(line)
		if other.is_empty() and ms.size() > 0: totals.ok += 1
		# still: three-quarter view of every file
		var name: String = f.get_file().get_basename(); var grp: String = f.get_base_dir().get_file()
		var box := _aabb(inst)
		_frame(box, 35.0 if grp != "pieces" else -35.0, 12.0 if grp != "pieces" else 24.0)
		await _shot("%s/%s__%s.png" % [OUT, grp, name])
		# turntables for characters and animals
		if grp in ["cast", "keepers", "bosses", "wildlife", "foes"]:
			for y: int in [0, 90, 180, 270]:
				_frame(box, y, 8.0); await _shot("%s/turn__%s__%03d.png" % [OUT, name, y])
		# animated frames: the first clip with a hit event, else the first clip, at 4 times
		if ap and n_anim:
			var pick := ""
			for a: String in ap.get_animation_list():
				if not String(a).ends_with("_idle") and not String(a).contains("stance") and not String(a).contains("ready") and a != "RESET": pick = a; break
			if pick == "": pick = String(ap.get_animation_list()[0])
			var L := ap.get_animation(pick).length
			ap.play(pick)
			for k in 4:
				ap.seek(L * k / 3.0, true); ap.pause()
				_frame(_aabb(inst).merge(box), 70.0, 8.0)
				await _shot("%s/anim__%s__%s__%d.png" % [OUT, name, pick, k])
			report[-1] += " shot_clip=" + pick
		inst.queue_free(); await process_frame
	report.append("TOTAL files=%d clean=%d toon_surfaces=%d other_surfaces=%d animations=%d" % [totals.files, totals.ok, totals.toon, totals.other, totals.anims])
	# VFX shaders: compile by drawing a quad with each
	for s: String in ["vfx_band_add", "vfx_band_mix", "vfx_band_shadow"]:
		var sh: Shader = load("res://art/vfx/%s.gdshader" % s)
		var mi := MeshInstance3D.new(); var q := QuadMesh.new(); q.size = Vector2(2, 2); mi.mesh = q
		var sm := ShaderMaterial.new(); sm.shader = sh; mi.material_override = sm; holder.add_child(mi)
		cam.look_at_from_position(Vector3(0, 0, 3), Vector3.ZERO, Vector3.UP)
		await _shot("%s/vfx__%s.png" % [OUT, s])
		report.append("VFX %s loaded=%s uniforms=%d" % [s, sh != null, sh.get_shader_uniform_list().size() if sh else -1])
		mi.queue_free(); await process_frame
	var fa := FileAccess.open(OUT + "/report.txt", FileAccess.WRITE); fa.store_string("\n".join(PackedStringArray(report))); fa.close()
	print("CHECK DONE ", report[-4] if report.size() > 3 else "")
	quit()
