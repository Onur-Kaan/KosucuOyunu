"""
Models the supply crate used as the breakable obstacle in Kosucu Adam.

Polygon modeling steps (all done with Blender operators, so the result is a normal editable
mesh in Crate.blend):
  1. 1 m cube, cube-projected UVs: every side covers the whole texture (metal frame on the border,
     wooden planks in the middle of Crate_Albedo.png).
  2. Every side is inset and pushed inwards -> a recessed wooden panel inside a raised frame.
  3. A bevel rounds all outer edges, a weighted-normal pass keeps the flat faces flat.
  4. A material with the project's albedo / normal textures is assigned, then the model is saved
     as Crate.blend and exported as FBX for Unity.

Run:  blender -b --python Blender/make_crate.py
"""
import math
import os

import bmesh
import bpy

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
TEXTURES = os.path.join(ROOT, "Assets", "KosucuOyunu", "Textures")
BLEND_PATH = os.path.join(ROOT, "Blender", "Crate.blend")
FBX_PATH = os.path.join(ROOT, "Assets", "KosucuOyunu", "Models", "Crate.fbx")

INSET = 0.13          # frame width (metres)
PANEL_DEPTH = 0.045   # how far the panel is pushed in
BEVEL = 0.03          # rounded outer edges


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def build_mesh():
    mesh = bpy.data.meshes.new("Crate")
    obj = bpy.data.objects.new("Crate", mesh)
    bpy.context.collection.objects.link(obj)

    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)

    # Cube projection: each face gets UVs 0..1 from its two in-plane axes.
    uv = bm.loops.layers.uv.new("UVMap")
    for face in bm.faces:
        n = face.normal
        axis = max(range(3), key=lambda i: abs(n[i]))
        a, b = [i for i in range(3) if i != axis]
        for loop in face.loops:
            co = loop.vert.co
            loop[uv].uv = (co[a] + 0.5, co[b] + 0.5)

    # Inset every side individually, then push the inner faces inwards along their normals.
    sides = list(bm.faces)
    result = bmesh.ops.inset_individual(bm, faces=sides, thickness=INSET, depth=0.0)
    for face in sides:   # after inset_individual the original faces are the inner panels
        for vert in face.verts:
            vert.co -= face.normal * PANEL_DEPTH
    del result

    bm.normal_update()
    bm.to_mesh(mesh)
    bm.free()
    return obj


def finish_object(obj):
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)

    bevel = obj.modifiers.new("Bevel", "BEVEL")
    bevel.width = BEVEL
    bevel.segments = 2
    bevel.limit_method = "ANGLE"
    bevel.angle_limit = math.radians(60)
    bevel.harden_normals = True
    bpy.ops.object.modifier_apply(modifier="Bevel")

    weighted = obj.modifiers.new("WeightedNormal", "WEIGHTED_NORMAL")
    weighted.keep_sharp = True
    bpy.ops.object.modifier_apply(modifier="WeightedNormal")
    bpy.ops.object.shade_smooth()

    # Recalculate outward normals (no inverted faces in the export).
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.mesh.normals_make_consistent(inside=False)
    bpy.ops.object.mode_set(mode="OBJECT")


def make_material(obj):
    mat = bpy.data.materials.new("Crate_PBR")
    mat.use_nodes = True
    nodes, links = mat.node_tree.nodes, mat.node_tree.links
    bsdf = nodes["Principled BSDF"]

    albedo = nodes.new("ShaderNodeTexImage")
    albedo.image = bpy.data.images.load(os.path.join(TEXTURES, "Crate_Albedo.png"))
    links.new(albedo.outputs["Color"], bsdf.inputs["Base Color"])

    normal_tex = nodes.new("ShaderNodeTexImage")
    normal_tex.image = bpy.data.images.load(os.path.join(TEXTURES, "Crate_Normal.png"))
    normal_tex.image.colorspace_settings.name = "Non-Color"
    normal_map = nodes.new("ShaderNodeNormalMap")
    links.new(normal_tex.outputs["Color"], normal_map.inputs["Color"])
    links.new(normal_map.outputs["Normal"], bsdf.inputs["Normal"])

    bsdf.inputs["Roughness"].default_value = 0.75
    obj.data.materials.append(mat)


def main():
    clear_scene()
    obj = build_mesh()
    finish_object(obj)
    make_material(obj)

    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH, relative_remap=True)
    bpy.ops.export_scene.fbx(
        filepath=FBX_PATH,
        use_selection=True,
        apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z",
        axis_up="Y",
        mesh_smooth_type="OFF",
        use_tspace=False,   # Unity computes tangents (MikkTSpace) on import
        bake_space_transform=True,
    )
    me = obj.data
    print(f"[crate] {len(me.vertices)} vertices, {len(me.polygons)} faces -> {FBX_PATH}")


main()
