@tool
extends EditorScenePostImport
# Ramiris (DRAFT, art thread): on import of a proxy .glb, swap every material named toon_* for the toon band shader.
# Set it as the scene's Import Script (Import dock > Import Script). Shade comes from the material's glTF extras
# (ramiris_toon.shade) when Godot keeps them as metadata, else from the albedo darkened toward dusk violet.
const TOON := preload("res://art/toon/toon_band.gdshader")
const DUSK := Color("3a3448")

func _post_import(scene: Node) -> Object:
	_walk(scene)
	return scene

func _walk(n: Node) -> void:
	var mi := n as MeshInstance3D
	if mi and mi.mesh:
		for i in mi.mesh.get_surface_count():
			var m: Material = mi.mesh.surface_get_material(i)
			if m is BaseMaterial3D and m.resource_name.begins_with("toon_"):
				mi.mesh.surface_set_material(i, _toon(m as BaseMaterial3D))
	for c in n.get_children():
		_walk(c)

func _toon(m: BaseMaterial3D) -> ShaderMaterial:
	var s := ShaderMaterial.new()
	s.shader = TOON
	s.resource_name = m.resource_name
	var a := m.albedo_color
	var shade := Color(a.r * 0.47 + DUSK.r * 0.22, a.g * 0.47 + DUSK.g * 0.22, a.b * 0.47 + DUSK.b * 0.22)
	var ex: Variant = m.get_meta("extras", {})
	if ex is Dictionary and (ex as Dictionary).has("ramiris_toon"):
		var rt: Variant = (ex as Dictionary)["ramiris_toon"]
		if rt is Dictionary and (rt as Dictionary).get("shade"):
			shade = Color(str((rt as Dictionary)["shade"]))
	s.set_shader_parameter("albedo", a)
	s.set_shader_parameter("shade", shade)
	if m.emission_enabled:
		s.set_shader_parameter("emission", m.emission)
	return s
