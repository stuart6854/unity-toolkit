# Blender side of the Toolkit package's Blender sync (com.stumillman.toolkit). MIT licence.
# Exports FBX into a Unity project on save, and streams a live preview to the open Unity editor.

import base64
import json
import os
import re
import socket
import time

import bpy
import numpy as np
from bpy.app.handlers import persistent

bl_info = {
    "name": "Toolkit Unity Sync",
    "author": "Stu Millman",
    "version": (1, 0, 0),
    "blender": (4, 2, 0),
    "location": "3D View > Sidebar > Unity",
    "description": "Export to a Unity project on save, with an optional live preview in the Unity editor",
    "category": "Import-Export",
}

ADDON = __name__
PROTOCOL = 1
CONFIG_PATH = "ProjectSettings/StuMillmanToolkit/BlenderSync.json"
DEFAULT_CONFIG = {"modelsFolder": "Assets/_Project/Art/Models/Blender", "sourceFolder": "Blender", "port": 9400}
GEOMETRY_TYPES = {'MESH', 'CURVE', 'SURFACE', 'FONT', 'META'}
OBJECT_TYPES = GEOMETRY_TYPES | {'EMPTY', 'ARMATURE'}
COLLISION_PREFIXES = ("UCX_", "UBX_", "USP_", "UCP_", "UMC_")
LOWER_LOD = re.compile(r"_LOD[1-9]\d*$", re.IGNORECASE)
MAX_LIVE_CORNERS = 2_000_000


# --- Unity project -----------------------------------------------------------

def is_project(path):
    return os.path.isdir(os.path.join(path, "Assets")) and \
        os.path.isfile(os.path.join(path, "ProjectSettings", "ProjectVersion.txt"))


def get_prefs():
    addon = bpy.context.preferences.addons.get(ADDON)
    return addon.preferences if addon else None


def find_project():
    """The Unity project that contains the .blend file, else the one set in the add-on preferences."""
    if bpy.data.filepath:
        folder = os.path.dirname(os.path.realpath(bpy.data.filepath))
        while True:
            if is_project(folder):
                return folder
            parent = os.path.dirname(folder)
            if parent == folder:
                break
            folder = parent

    prefs = get_prefs()
    if prefs and prefs.project_path:
        folder = os.path.realpath(bpy.path.abspath(prefs.project_path))
        if is_project(folder):
            return folder
    return None


def read_config(project):
    config = dict(DEFAULT_CONFIG)
    if project:
        try:
            with open(os.path.join(project, CONFIG_PATH), encoding="utf-8-sig") as file:
                config.update({k: v for k, v in json.load(file).items() if v})
        except (OSError, ValueError):
            pass
    return config


def export_folder(project, config):
    """Asset path to export to. Mirrors the .blend file's subfolder of the project's source folder."""
    folder = config["modelsFolder"]
    source = os.path.realpath(os.path.join(project, config["sourceFolder"]))
    try:
        relative = os.path.relpath(os.path.dirname(os.path.realpath(bpy.data.filepath)), source)
    except ValueError:  # Another drive on Windows
        return folder
    relative = relative.replace("\\", "/")
    return folder if relative == "." or relative.split("/")[0] == ".." else f"{folder}/{relative}"


# --- Export ------------------------------------------------------------------

def is_collision(name):
    return name.upper().startswith(COLLISION_PREFIXES)


def is_exported(obj):
    if obj.type not in OBJECT_TYPES or obj.name.startswith("_"):
        return False
    if obj.users_collection and all(c.name.startswith("_") for c in obj.users_collection):
        return False
    # Collision shapes are often disabled in renders, so they always count.
    return not obj.hide_render or is_collision(obj.name)


def safe_name(name):
    return re.sub(r'[<>:"/\\|?*]', "_", name).strip()


def export_groups(scene, view_layer):
    """(file name, objects) for each FBX to write."""
    objects = [o for o in view_layer.objects if is_exported(o)]
    if scene.toolkit_unity_sync.mode == 'COLLECTIONS':
        groups = []
        for collection in scene.collection.children:
            if collection.name.startswith("_"):
                continue
            members = set(collection.all_objects)
            groups.append((safe_name(collection.name), [o for o in objects if o in members]))
    else:
        blend = os.path.splitext(os.path.basename(bpy.data.filepath))[0]
        groups = [(safe_name(scene.toolkit_unity_sync.name or blend), objects)]
    return [g for g in groups if g[1]]


def is_animated(obj):
    keys = getattr(obj.data, "shape_keys", None)
    return any(d and d.animation_data and (d.animation_data.action or d.animation_data.nla_tracks) for d in (obj, keys))


def export_fbx(path, objects):
    # Unity ignores names starting with a dot, so it never imports a half-written file.
    temp = os.path.join(os.path.dirname(path), "." + os.path.basename(path))
    os.makedirs(os.path.dirname(path), exist_ok=True)
    try:
        # The override exports hidden objects too, and leaves the user's selection alone.
        with bpy.context.temp_override(selected_objects=objects):
            bpy.ops.export_scene.fbx(
                filepath=temp,
                check_existing=False,
                use_selection=True,
                object_types={'MESH', 'OTHER', 'EMPTY', 'ARMATURE'},
                # Zero rotation and a scale of 1 in Unity. Blender's front (-Y) becomes Unity's forward (+Z).
                axis_forward='-Z',
                axis_up='Y',
                apply_scale_options='FBX_SCALE_ALL',
                # Blender's exporter breaks rigs with this on, so rigged files get a -90 X rotation on the root instead.
                bake_space_transform=not any(o.type == 'ARMATURE' for o in objects),
                use_mesh_modifiers=True,
                mesh_smooth_type='FACE',
                add_leaf_bones=False,
                bake_anim=any(is_animated(o) for o in objects),
            )
        os.replace(temp, path)
    finally:
        if os.path.exists(temp):
            os.remove(temp)


def export_all():
    """Exports the file. Returns the asset paths written. Raises RuntimeError with a message for the user."""
    if not bpy.data.filepath:
        raise RuntimeError("Save the .blend file first")
    project = find_project()
    if not project:
        raise RuntimeError("No Unity project found. Save the .blend inside one, or set it in the add-on preferences")

    folder = export_folder(project, read_config(project))
    groups = export_groups(bpy.context.scene, bpy.context.view_layer)
    if not groups:
        raise RuntimeError("Nothing to export")

    assets = []
    for name, objects in groups:
        asset = f"{folder}/{name}.fbx"
        export_fbx(os.path.join(project, asset), objects)
        assets.append(asset)
    live.on_exported(assets)
    return assets


# --- Live link ---------------------------------------------------------------
# Newline-separated JSON over a local socket. Everything is converted to Unity's axes here, the same way as the
# FBX export: (x, y, z) -> (-x, z, -y).

def encode(array, dtype):
    return base64.b64encode(np.ascontiguousarray(array, dtype=dtype).tobytes()).decode("ascii")


def to_unity(vectors):
    v = vectors.reshape(-1, 3)
    return np.column_stack((-v[:, 0], v[:, 2], -v[:, 1]))


def mesh_message(obj, depsgraph):
    message = {"name": obj.name, "v": "", "n": "", "uv": "", "sub": []}
    evaluated = obj.evaluated_get(depsgraph)
    mesh = evaluated.to_mesh()
    if mesh is None:
        return message
    try:
        corners = len(mesh.loops)
        if corners > MAX_LIVE_CORNERS:
            print(f"[Toolkit] {obj.name} is too large for the live link, skipped")
            return message
        if corners == 0:
            return message

        # One vertex per face corner, so split normals and UV seams just work.
        indices = np.empty(corners, np.int32)
        mesh.loops.foreach_get("vertex_index", indices)
        positions = np.empty(len(mesh.vertices) * 3, np.float32)
        mesh.vertices.foreach_get("co", positions)
        normals = np.empty(corners * 3, np.float32)
        mesh.corner_normals.foreach_get("vector", normals)
        message["v"] = encode(to_unity(positions)[indices], "<f4")
        message["n"] = encode(to_unity(normals), "<f4")

        if mesh.uv_layers.active:
            uvs = np.empty(corners * 2, np.float32)
            mesh.uv_layers.active.uv.foreach_get("vector", uvs)
            message["uv"] = encode(uvs, "<f4")

        mesh.calc_loop_triangles()
        count = len(mesh.loop_triangles)
        triangles = np.empty(count * 3, np.int32)
        mesh.loop_triangles.foreach_get("loops", triangles)
        slots = np.empty(count, np.int32)
        mesh.loop_triangles.foreach_get("material_index", slots)
        # Mirroring the X axis flips the winding.
        triangles = triangles.reshape(-1, 3)[:, (0, 2, 1)]
        slot_count = max(1, len(obj.material_slots))
        slots = np.clip(slots, 0, slot_count - 1)
        message["sub"] = [encode(triangles[slots == i], "<i4") for i in range(slot_count)]
        return message
    finally:
        evaluated.to_mesh_clear()


def is_live(obj):
    # Collision shapes and lower LODs would only cover the model.
    return is_exported(obj) and not is_collision(obj.name) and not LOWER_LOD.search(obj.name) and obj.visible_get()


def object_message(obj, included, depsgraph):
    parent = obj.parent
    while parent and parent.name not in included:
        parent = parent.parent
    matrix = obj.evaluated_get(depsgraph).matrix_world
    if parent:
        matrix = parent.evaluated_get(depsgraph).matrix_world.inverted_safe() @ matrix
    position, rotation, scale = matrix.decompose()
    return {
        "name": obj.name,
        "parent": parent.name if parent else "",
        "mesh": obj.type in GEOMETRY_TYPES,
        "pos": [-position.x, position.z, -position.y],
        "rot": [rotation.x, -rotation.z, rotation.y, rotation.w],
        "scl": [scale.x, scale.z, scale.y],
        "mats": [s.material.name if s.material else "" for s in obj.material_slots],
    }


class LiveLink:
    INTERVAL = 0.1
    RETRY = 2.0

    def __init__(self):
        self.enabled = False
        self.reset()

    def reset(self):
        self.socket = None
        self.identity = None
        self.received = b""
        self.next_try = 0.0
        self.dirty = False
        self.geometry = set()
        self.sent = set()
        self.send_all = True

    @property
    def connected(self):
        return self.socket is not None

    def start(self):
        self.enabled = True
        self.next_try = 0.0
        if not bpy.app.timers.is_registered(live_tick):
            bpy.app.timers.register(live_tick, persistent=True)

    def stop(self):
        self.enabled = False
        self.close()

    def close(self):
        if self.socket:
            self.socket.close()
        self.reset()

    def resync(self):
        self.send_all = True
        self.dirty = True

    @staticmethod
    def get_identity():
        settings = bpy.context.scene.toolkit_unity_sync
        return bpy.data.filepath, settings.mode, settings.name

    def tick(self):
        try:
            if self.connected and self.identity != self.get_identity():
                self.close()  # Reconnect, so Unity gets the new file names.
            if not self.connected:
                self.connect()
            if self.connected:
                self.receive()
                if self.dirty:
                    self.send_update()
        except OSError:
            self.close()
            self.next_try = time.monotonic() + self.RETRY

    def connect(self):
        if time.monotonic() < self.next_try:
            return
        self.next_try = time.monotonic() + self.RETRY
        project = find_project()
        config = read_config(project)
        connection = socket.create_connection(("127.0.0.1", int(config["port"])), timeout=0.25)
        connection.settimeout(5.0)
        self.socket = connection
        self.identity = self.get_identity()

        assets = []
        if project and bpy.data.filepath:
            folder = export_folder(project, config)
            assets = [f"{folder}/{name}.fbx" for name, _ in export_groups(bpy.context.scene, bpy.context.view_layer)]
        name = os.path.splitext(os.path.basename(bpy.data.filepath))[0] or "Untitled"
        self.send({"t": "hello", "protocol": PROTOCOL, "name": name, "assets": assets})
        self.resync()

    def send(self, message):
        self.socket.sendall(json.dumps(message, separators=(",", ":")).encode("utf-8") + b"\n")

    def receive(self):
        self.socket.setblocking(False)
        try:
            while True:
                data = self.socket.recv(4096)
                if not data:
                    raise ConnectionResetError
                self.received += data
        except BlockingIOError:
            pass
        finally:
            self.socket.settimeout(5.0)

        *lines, self.received = self.received.split(b"\n")
        if any(b"resync" in line for line in lines):
            self.resync()

    def send_update(self):
        depsgraph = bpy.context.evaluated_depsgraph_get()
        objects = [o for o in bpy.context.view_layer.objects if is_live(o)]
        included = {o.name for o in objects}
        if not self.send_all:
            # Objects that just appeared (new, renamed or unhidden) need their mesh too.
            self.geometry |= included - self.sent
        meshes = [mesh_message(o, depsgraph) for o in objects
                  if o.type in GEOMETRY_TYPES and (self.send_all or o.name in self.geometry)]
        self.dirty = False
        self.send_all = False
        self.geometry = set()
        self.sent = included
        self.send({
            "t": "update",
            "unit": bpy.context.scene.unit_settings.scale_length,
            "objects": [object_message(o, included, depsgraph) for o in objects],
            "meshes": meshes,
        })

    def on_depsgraph(self, depsgraph):
        for update in depsgraph.updates:
            item = update.id.original
            if isinstance(item, bpy.types.Object):
                if update.is_updated_geometry:
                    self.geometry.add(item.name)
                    self.dirty = True
                elif update.is_updated_transform:
                    self.dirty = True
            elif isinstance(item, (bpy.types.Scene, bpy.types.Collection, bpy.types.Material)):
                self.dirty = True

    def on_exported(self, assets):
        """Unity imports the files and drops the preview. The next edit sends everything again."""
        if not self.connected:
            return
        try:
            self.send({"t": "saved", "assets": assets})
            self.dirty = False
            self.send_all = True
        except OSError:
            self.close()


live = LiveLink()


def live_tick():
    if not live.enabled:
        return None
    try:
        live.tick()
    except Exception as error:  # A failing timer is removed by Blender, so report it and carry on.
        print(f"[Toolkit] Live link: {error!r}")
        live.dirty = False
    return live.INTERVAL


# --- Handlers ----------------------------------------------------------------

last_result = ""


def run_export():
    global last_result
    try:
        assets = export_all()
        last_result = "Exported " + ", ".join(os.path.basename(a) for a in assets)
        return True
    except Exception as error:
        last_result = f"Export failed: {error}"
        return False
    finally:
        print(f"[Toolkit] {last_result}")


@persistent
def on_save(*_):
    prefs = get_prefs()
    # Files that aren't part of a Unity project are left alone.
    if prefs and prefs.export_on_save and bpy.context.scene.toolkit_unity_sync.enabled and find_project():
        run_export()


@persistent
def on_load(*_):
    # Another file: reconnect so Unity gets its name.
    live.close()


@persistent
def on_depsgraph_update(_scene, depsgraph):
    if live.connected:
        live.on_depsgraph(depsgraph)


# --- UI ----------------------------------------------------------------------

class ToolkitSyncPreferences(bpy.types.AddonPreferences):
    bl_idname = ADDON

    project_path: bpy.props.StringProperty(
        name="Unity Project", subtype='DIR_PATH',
        description="Used when the .blend file isn't inside a Unity project")
    export_on_save: bpy.props.BoolProperty(name="Export on Save", default=True)

    def draw(self, _context):
        self.layout.prop(self, "project_path")
        self.layout.prop(self, "export_on_save")


class ToolkitSyncSettings(bpy.types.PropertyGroup):
    enabled: bpy.props.BoolProperty(name="Sync This File", default=True)
    mode: bpy.props.EnumProperty(name="Export", items=[
        ('FILE', "One FBX", "The whole file as one FBX"),
        ('COLLECTIONS', "FBX per Collection", "One FBX for each top-level collection"),
    ])
    name: bpy.props.StringProperty(name="Name", description="FBX file name. Empty = the .blend file's name")


class TOOLKIT_OT_export(bpy.types.Operator):
    bl_idname = "toolkit.unity_export"
    bl_label = "Export to Unity"
    bl_description = "Export to the Unity project now"

    def execute(self, _context):
        ok = run_export()
        self.report({'INFO'} if ok else {'ERROR'}, last_result)
        return {'FINISHED'} if ok else {'CANCELLED'}


class TOOLKIT_OT_live_link(bpy.types.Operator):
    bl_idname = "toolkit.unity_live_link"
    bl_label = "Live Link"
    bl_description = "Preview changes in the open Unity editor. Turn on Live Link in Unity too"

    def execute(self, _context):
        if live.enabled:
            live.stop()
        else:
            live.start()
        return {'FINISHED'}


class TOOLKIT_PT_sync(bpy.types.Panel):
    bl_label = "Unity Sync"
    bl_idname = "TOOLKIT_PT_sync"
    bl_space_type = 'VIEW_3D'
    bl_region_type = 'UI'
    bl_category = "Unity"

    def draw(self, context):
        layout = self.layout
        settings = context.scene.toolkit_unity_sync
        prefs = get_prefs()

        project = find_project()
        layout.label(text=os.path.basename(project) if project else "No Unity project found",
                     icon='CHECKMARK' if project else 'ERROR')
        if not project and prefs:
            layout.prop(prefs, "project_path", text="")

        layout.prop(settings, "enabled")
        column = layout.column()
        column.enabled = settings.enabled
        if prefs:
            column.prop(prefs, "export_on_save")
        column.prop(settings, "mode", text="")
        if settings.mode == 'FILE':
            column.prop(settings, "name")
        layout.operator("toolkit.unity_export", icon='EXPORT')
        if last_result:
            layout.label(text=last_result)

        text = "Live Link: off" if not live.enabled else \
            "Live Link: connected" if live.connected else "Live Link: waiting for Unity"
        layout.operator("toolkit.unity_live_link", text=text, icon='LINKED' if live.connected else 'UNLINKED',
                        depress=live.enabled)


CLASSES = (ToolkitSyncPreferences, ToolkitSyncSettings, TOOLKIT_OT_export, TOOLKIT_OT_live_link, TOOLKIT_PT_sync)


def register():
    for cls in CLASSES:
        bpy.utils.register_class(cls)
    bpy.types.Scene.toolkit_unity_sync = bpy.props.PointerProperty(type=ToolkitSyncSettings)
    bpy.app.handlers.save_post.append(on_save)
    bpy.app.handlers.load_post.append(on_load)
    bpy.app.handlers.depsgraph_update_post.append(on_depsgraph_update)


def unregister():
    live.stop()
    bpy.app.handlers.depsgraph_update_post.remove(on_depsgraph_update)
    bpy.app.handlers.load_post.remove(on_load)
    bpy.app.handlers.save_post.remove(on_save)
    del bpy.types.Scene.toolkit_unity_sync
    for cls in reversed(CLASSES):
        bpy.utils.unregister_class(cls)
