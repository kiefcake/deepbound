"""A character made of parts on rig pivots: collects shapes, previews them and writes the FBX the game loads."""
import json
import math
from collections import OrderedDict
from pathlib import Path

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector

import forge

ROOT = Path(__file__).resolve().parents[2]
TEXTURES = ROOT / "Assets/Art/Generated"
METAL = {"Steel": (0.6, 0.52), "Gold": (0.9, 0.55)}

# The rest pose of HumanoidRig as CharacterArt.BuildSkeleton lays it out: parent, position, Unity euler angles.
HUMANOID = OrderedDict((
    ("Hips", (None, (0, 0.92, 0), (0, 0, 0))),
    ("Torso", ("Hips", (0, 0, 0), (0, 0, 0))),
    ("Head", ("Torso", (0, 0.66, 0), (0, 0, 0))),
    ("ArmR", ("Torso", (0.21, 0.58, 0), (0, 0, 0))),
    ("ArmL", ("Torso", (-0.21, 0.58, 0), (0, 0, 0))),
    ("LegR", ("Hips", (0.1, -0.04, 0), (0, 0, 0))),
    ("LegL", ("Hips", (-0.1, -0.04, 0), (0, 0, 0))),
    ("Grip", ("ArmR", (0, -0.6, 0), (80, 0, 0))),
))


def to_linear(hex_colour):
    c = [int(hex_colour[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return [x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c]


class Figure:
    def __init__(self, name, pivots=None, halves=None, late=(), early=()):
        """`pivots` adds hooks to the humanoid ones. `halves` maps a pivot to a second one at the same place that takes
        the left half of its parts, for a figure whose two sides are recoloured apart. `late` pivots are only shown in
        the last form of a boss and `early` ones only before it; the game does the switching, the preview shows both."""
        bpy.ops.wm.read_factory_settings(use_empty=True)
        self.name = name
        self.pivots = OrderedDict(HUMANOID)
        self.pivots.update(pivots or {})
        self.groups = OrderedDict()
        self.limits = {}
        self.halves = halves or {}
        self.late, self.early = set(late), set(early)
        for whole, left in self.halves.items():
            self.pivots[left] = (whole, (0, 0, 0), (0, 0, 0))

    def add(self, pivot, part, material, colour, *shapes, angle=40, glow=None, tris=None):
        """Puts shapes on a pivot. Parts of one pivot sharing a name, material and colour become one mesh, so one
        renderer. `angle` is the crease angle; `glow` the emission strength of a Glow part;
        `tris` the most triangles the finished mesh may have, taken from wherever they show least."""
        key = (pivot, part, material, colour, glow)
        self.groups.setdefault(key, []).extend((s, angle) for s in shapes)
        if tris:
            self.limits[key] = tris
        return self

    def both(self, pivot, part, material, colour, *shapes, **kw):
        """Adds shapes modelled for the right side to the right pivot and their mirror image to the left one."""
        self.add(pivot + "R", part, material, colour, *shapes, **kw)
        self.add(pivot + "L", part, material, colour, *(s.mirror() for s in shapes), **kw)
        return self

    def matrix(self, pivot):
        parent, at, euler = self.pivots[pivot]
        rot = forge.unity_euler(*euler)
        m = np.eye(4)
        m[:3, :3], m[:3, 3] = rot, at
        return m if parent is None else self.matrix(parent) @ m

    # ------------------------------------------------------------ building the Blender scene

    def build(self):
        change = forge.TO_BLENDER.to_4x4()
        empties = {}
        for pivot, (parent, at, euler) in self.pivots.items():
            e = bpy.data.objects.new(pivot, None)
            e.empty_display_size = 0.05
            bpy.context.scene.collection.objects.link(e)
            local = np.eye(4)
            local[:3, :3], local[:3, 3] = forge.unity_euler(*euler), at
            e.parent = empties.get(parent)
            e.matrix_local = change @ Matrix(local.tolist()) @ change.inverted()
            empties[pivot] = e
        self.objects = []
        for key, shapes in self.groups.items():
            pivot, part, material, colour, glow = key
            obj = self._mesh("__".join((part, material, colour if glow is None else "%s_%g" % (colour, glow), pivot)), shapes, self.limits.get(key), pivot in self.halves)
            obj.data.materials.append(self._material(material, colour, glow))
            sides = [obj]
            if pivot in self.halves:
                left = split_left(obj, obj.name[:-len(pivot)] + self.halves[pivot])
                sides = [o for o in (obj, left) if len(o.data.polygons)]
            for o in sides:
                o.parent = empties[o.name.split("__")[3]]
                self.objects.append(o)
        return self

    def _mesh(self, name, shapes, limit, halved):
        parts = []
        share = min(1, limit / sum(forge.triangles(s) for s, _ in shapes)) if limit else 1
        for shape, angle in shapes:
            obj = forge.to_object(shape, name)
            if share < 1:
                bpy.context.view_layer.objects.active = obj
                mod = obj.modifiers.new("Limit", "DECIMATE")
                mod.ratio, mod.use_collapse_triangulate = share, True
                bpy.ops.object.modifier_apply(modifier=mod.name)
            if halved:
                cut_middle(obj.data)
            shade(obj, shape, angle)
            parts.append(obj)
        bpy.ops.object.select_all(action="DESELECT")
        for o in parts:
            o.select_set(True)
        bpy.context.view_layer.objects.active = parts[0]
        if len(parts) > 1:
            bpy.ops.object.join()
        obj = parts[0]
        obj.name = obj.data.name = name
        project_uv(obj)
        return obj

    def _material(self, material, colour, glow):
        name = "%s %s %s" % (material, colour, glow)
        if name in bpy.data.materials:
            return bpy.data.materials[name]
        m = bpy.data.materials.new(name)
        m.use_nodes = True
        nodes, links = m.node_tree.nodes, m.node_tree.links
        bsdf = next(n for n in nodes if n.type == "BSDF_PRINCIPLED")
        tint = (*to_linear(colour), 1)
        if material == "Glow":
            bsdf.inputs["Base Color"].default_value = (0, 0, 0, 1)
            bsdf.inputs["Emission Color"].default_value = tint
            bsdf.inputs["Emission Strength"].default_value = glow or 1
            return m
        metal, smoothness = METAL.get(material, (0, 0.12))
        bsdf.inputs["Metallic"].default_value = metal
        bsdf.inputs["Roughness"].default_value = 1 - smoothness
        albedo = TEXTURES / (material + "_Albedo.png")
        if not albedo.exists():
            bsdf.inputs["Base Color"].default_value = tint
            return m
        tex = nodes.new("ShaderNodeTexImage")
        tex.image = bpy.data.images.load(str(albedo), check_existing=True)
        mix = nodes.new("ShaderNodeMix")
        mix.data_type, mix.blend_type = "RGBA", "MULTIPLY"
        mix.inputs["Factor"].default_value = 1
        links.new(tex.outputs["Color"], mix.inputs[6])
        mix.inputs[7].default_value = tint
        links.new(mix.outputs[2], bsdf.inputs["Base Color"])
        bump = nodes.new("ShaderNodeTexImage")
        bump.image = bpy.data.images.load(str(TEXTURES / (material + "_Normal.png")), check_existing=True)
        bump.image.colorspace_settings.name = "Non-Color"
        normal = nodes.new("ShaderNodeNormalMap")
        links.new(bump.outputs["Color"], normal.inputs["Color"])
        links.new(normal.outputs["Normal"], bsdf.inputs["Normal"])
        return m

    # ------------------------------------------------------------ output

    def report(self):
        totals = OrderedDict()
        for o in self.objects:
            part, _, _, pivot = o.name.split("__")
            n = sum(len(p.vertices) - 2 for p in o.data.polygons)
            totals.setdefault(pivot, []).append((part, n))
        whole = 0
        for pivot, parts in totals.items():
            n = sum(k for _, k in parts)
            whole += 0 if pivot in self.late else n
            print("[figure] %-10s %6d  %s" % (pivot, n, ", ".join("%s %d" % p for p in parts)))
        print("[figure] %s: %d triangles shown at first, in %d meshes" % (self.name, whole, len(self.objects)))

    def show(self, last=False, only=None):
        hidden = self.early if last else self.late
        for o in self.objects:
            pivot = o.name.split("__")[3]
            o.hide_render = pivot not in only if only else pivot in hidden

    def export(self, path):
        """Writes the meshes to an FBX and the hooks they hang on to a JSON file beside it. The meshes go in unparented:
        Blender's exporter turns every second level of a hierarchy the wrong way when it bakes the axes."""
        path.parent.mkdir(parents=True, exist_ok=True)
        for o in self.objects:
            o.parent = None
            o.matrix_world = Matrix.Identity(4)
            # The game tints its own materials; these would also write this machine's folder names into the file.
            o.data.materials.clear()
        bpy.ops.export_scene.fbx(filepath=str(path), object_types={"MESH"}, apply_scale_options="FBX_SCALE_ALL",
                                 axis_forward="-Z", axis_up="Y", bake_space_transform=True, mesh_smooth_type="OFF",
                                 use_tspace=False, add_leaf_bones=False, bake_anim=False, path_mode="STRIP")
        axes = lambda t: dict(zip("xyz", t))
        hooks = [{"Name": n, "Parent": parent, "Position": axes(at), "Euler": axes(euler)}
                 for n, (parent, at, euler) in self.pivots.items() if n not in HUMANOID]
        path.with_suffix(".json").write_text(json.dumps({"Hooks": hooks}, indent=1) + "\n", encoding="utf-8", newline="\n")
        print("[figure] wrote %s" % path)

    def save(self, path):
        bpy.ops.wm.save_as_mainfile(filepath=str(path), compress=True)

    def bounds(self, only=None):
        bpy.context.view_layer.update()
        pts = [o.matrix_world @ Vector(c) for o in self.objects if (o.name.split("__")[3] != "Grip" if only is None else o.name.split("__")[3] in only) for c in o.bound_box]
        return np.min(pts, axis=0), np.max(pts, axis=0)

    def render(self, folder, views, size=720):
        scene = bpy.context.scene
        scene.render.engine = "BLENDER_EEVEE"
        scene.eevee.taa_render_samples = 8
        scene.render.resolution_x = scene.render.resolution_y = size
        scene.render.image_settings.file_format = "PNG"
        scene.view_settings.view_transform = "AgX"
        world = bpy.data.worlds.new("Stage")
        world.use_nodes = True
        world.node_tree.nodes["Background"].inputs[0].default_value = (0.05, 0.05, 0.06, 1)
        world.node_tree.nodes["Background"].inputs[1].default_value = 1.0
        scene.world = world
        cam = bpy.data.objects.new("Camera", bpy.data.cameras.new("Camera"))
        cam.data.type = "PERSP"
        cam.data.angle = math.radians(24)
        scene.collection.objects.link(cam)
        scene.camera = cam
        rig = bpy.data.objects.new("Lights", None)
        scene.collection.objects.link(rig)
        # The key light stays with the camera, as the gallery turns the model and not the lamps.
        for at, power, colour, radius in (((1.6, -3.6, 1.9), 520, (1, 0.95, 0.88), 0.25), ((-2.2, -3.2, 0.6), 200, (0.9, 0.94, 1), 0.6), ((-1.4, 2.6, 2.4), 320, (0.8, 0.86, 1), 0.3)):
            lamp = bpy.data.objects.new("Lamp", bpy.data.lights.new("Lamp", "POINT"))
            lamp.data.energy, lamp.data.color, lamp.data.shadow_soft_size = power, colour, radius
            lamp.location = at
            lamp.parent = rig
            scene.collection.objects.link(lamp)
        for tag, yaw, pitch, only in views:
            low, high = self.bounds(only)
            centre = Vector((low + high) / 2)
            span = max(high[2] - low[2], math.hypot(high[0] - low[0], high[1] - low[1]) * 0.75)
            dist = span * 0.56 / math.tan(cam.data.angle / 2)
            turn = Matrix.Rotation(math.radians(yaw), 4, "Z") @ Matrix.Rotation(math.radians(-pitch), 4, "X")
            cam.matrix_world = Matrix.Translation(centre) @ turn @ Matrix.Translation((0, -dist, 0)) @ Matrix.Rotation(math.radians(90), 4, "X")
            rig.matrix_world = Matrix.Translation(Vector((centre[0], centre[1], centre[2]))) @ Matrix.Rotation(math.radians(yaw), 4, "Z")
            scene.render.filepath = str(folder / (self.name + "_" + tag + ".png"))
            bpy.ops.render.render(write_still=True)


def shade(obj, shape, angle):
    mesh = obj.data
    if shape.detail:
        full = forge.to_object(shape.detail, "full")
        full.data.polygons.foreach_set("use_smooth", [True] * len(full.data.polygons))
        mesh.polygons.foreach_set("use_smooth", [True] * len(mesh.polygons))
        bpy.context.view_layer.objects.active = obj
        mod = obj.modifiers.new("Shading", "DATA_TRANSFER")
        mod.object = full
        mod.use_loop_data = True
        mod.data_types_loops = {"CUSTOM_NORMAL"}
        mod.loop_mapping = "POLYINTERP_NEAREST"
        bpy.ops.object.modifier_apply(modifier=mod.name)
        forge.discard(full)
        return
    mesh.set_sharp_from_angle(angle=math.radians(angle))
    mesh.polygons.foreach_set("use_smooth", [True] * len(mesh.polygons))
    bpy.context.view_layer.objects.active = obj
    mod = obj.modifiers.new("Weighted", "WEIGHTED_NORMAL")
    mod.keep_sharp = True
    bpy.ops.object.modifier_apply(modifier=mod.name)


def cut_middle(mesh):
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], dist=1e-5, plane_co=(0, 0, 0), plane_no=(1, 0, 0))
    bm.to_mesh(mesh)
    bm.free()


def split_left(obj, name):
    """Moves the faces on the figure's left (Blender's +x) to a new object, keeping the shading of both."""
    left = obj.copy()
    left.data = obj.data.copy()
    left.name = left.data.name = name
    bpy.context.scene.collection.objects.link(left)
    for o, drop in ((obj, lambda x: x > 0), (left, lambda x: x <= 0)):
        for p in o.data.polygons:
            p.select = drop(p.center.x)
        for v in o.data.vertices:
            v.select = False
        for e in o.data.edges:
            e.select = False
        bpy.ops.object.select_all(action="DESELECT")
        o.select_set(True)
        bpy.context.view_layer.objects.active = o
        bpy.context.tool_settings.mesh_select_mode = (False, False, True)
        bpy.ops.object.mode_set(mode="EDIT")
        bpy.ops.mesh.delete(type="FACE")
        bpy.ops.object.mode_set(mode="OBJECT")
    return left


def project_uv(obj):
    """Box projection at the density every baked surface expects. The baked textures tile, so seams do not show."""
    mesh = obj.data
    layer = mesh.uv_layers.new(name="UVMap") if not mesh.uv_layers else mesh.uv_layers[0]
    n = len(mesh.loops)
    co = np.empty(len(mesh.vertices) * 3)
    mesh.vertices.foreach_get("co", co)
    co = co.reshape(-1, 3)
    uv = np.empty((n, 2))
    for p in mesh.polygons:
        axis = max(range(3), key=lambda k: abs(p.normal[k]))
        a, b = ((1, 2), (0, 2), (0, 1))[axis]
        for l in p.loop_indices:
            q = co[mesh.loops[l].vertex_index]
            uv[l] = (q[a] * forge.UV_PER_METRE, q[b] * forge.UV_PER_METRE)
    layer.data.foreach_set("uv", uv.ravel())
