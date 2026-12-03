bl_info = {
    "name": "Chu2uDungeon Art Tools",
    "author": "Chu2uDungeon Project",
    "version": (0, 2, 0),
    "blender": (3, 6, 0),
    "location": "View3D > Sidebar (N) > Chu2u",
    "description": "Palette UV swatch picker, 2m DRPG grid & Chibi/FOE scale guides, pivot-to-bottom helper, and Unity FBX exporter for Chu2uDungeon.",
    "category": "Import-Export",
}

import os
import bpy
import bmesh
from mathutils import Vector

GRID_COLS = 16
GRID_ROWS = 16

# (id, label, row_from_top, col_from_left, hex_preview)
# Exact mirror of Unity PaletteMasterGenerator.cs (16x16 swatches, 8x8 px each in 128x128 PNG)
SWATCHES = [
    # Row 0: Chu2u (羽啾)
    ("chu2u_hair",      "羽啾-银白发",     0, 0,  "#F1F4F8"),
    ("chu2u_hair_sh",   "羽啾-发影灰",     0, 1,  "#C8CFE0"),
    ("chu2u_lime",      "羽啾-黄绿#D4DA7B",0, 2,  "#D4DA7B"),
    ("chu2u_black",     "羽啾-机能黑",     0, 3,  "#252A30"),
    ("chu2u_strap",     "羽啾-荧光绿带",   0, 4,  "#7CE875"),
    ("chu2u_sock",      "羽啾-焦糖橘袜",   0, 5,  "#DF924D"),
    ("chu2u_eye_purp",  "羽啾-渐紫瞳",     0, 6,  "#A488E8"),
    ("chu2u_eye_blue",  "羽啾-天蓝瞳",     0, 7,  "#6CC8F5"),
    ("chu2u_skin",      "羽啾-暖肤色",     0, 8,  "#FFE9DC"),
    ("chu2u_collar",    "羽啾-粉猫项圈",   0, 9,  "#F7B9CE"),
    ("chu2u_wire",      "羽啾-电线紫",     0, 10, "#979BE0"),
    ("chu2u_star",      "羽啾-天线黄星",   0, 11, "#FCE468"),

    # Row 1: Cosmic Cats (5 variants) & Props
    ("cat_green",       "宇宙猫-薄荷绿",   1, 0,  "#7CE875"),
    ("cat_green_hi",    "宇宙猫-绿高光",   1, 1,  "#C7F8C2"),
    ("cat_blue",        "宇宙猫-天蓝",     1, 2,  "#6AB8F7"),
    ("cat_blue_hi",     "宇宙猫-蓝高光",   1, 3,  "#C4E4FD"),
    ("cat_purple",      "宇宙猫-薰衣草紫", 1, 4,  "#B57BF5"),
    ("cat_red",         "宇宙猫-珊瑚红",   1, 5,  "#F06A78"),
    ("cat_yellow",      "宇宙猫-柠檬黄",   1, 6,  "#F5DC6E"),
    ("cat_outline",     "宇宙猫-贴纸白边", 1, 7,  "#FFFFFF"),
    ("prop_mic_purp",   "道具-麦克风紫",   1, 8,  "#B4AEF2"),
    ("prop_glow_org",   "道具-应援棒橙",   1, 9,  "#FF9D3B"),
    ("prop_glow_ylw",   "道具-应援棒亮黄", 1, 10, "#FFF07A"),
    ("prop_metal",      "道具-亮银金属",   1, 11, "#DCE3EC"),

    # Row 2: Viridis & Chlorophyll (二期预留)
    ("vir_hair",        "小松绿-草绿发",   2, 0,  "#8EB056"),
    ("vir_eye",         "小松绿-玫红瞳",   2, 1,  "#D95F76"),
    ("vir_egg",         "小松绿-荷包蛋黄", 2, 2,  "#F6C84C"),
    ("vir_brown",       "小松绿-园艺棕",   2, 3,  "#7D6352"),
    ("chl_body",        "叶绿素-奶绿肥鸡", 2, 4,  "#E2ECC8"),
    ("chl_leaf",        "叶绿素-嫩叶绿",   2, 5,  "#9CC46B"),
    ("chl_belly",       "叶绿素-奶白肚",   2, 6,  "#F9F4DF"),
    ("chl_emo",         "叶绿素-忧郁暗蓝", 2, 7,  "#46757D"),

    # Row 3: Sumire & Pink Axolotl (二期预留)
    ("sum_hair",        "枝堇-烟紫发",     3, 0,  "#B4A6BF"),
    ("sum_dress",       "枝堇-炭黑裙",     3, 1,  "#26232C"),
    ("sum_lace",        "枝堇-蕾丝白",     3, 2,  "#F6F4FA"),
    ("sum_vine",        "枝堇-深紫藤",     3, 3,  "#4E3170"),
    ("axo_pink",        "小粉螈-樱花粉",   3, 4,  "#F8C9D8"),
    ("axo_gill",        "小粉螈-深粉鳃",   3, 5,  "#EA98B5"),

    # Row 4: Dungeon 1F Bright Signal Atrium
    ("env_floor_a",     "迷宫-暖白石砖",   4, 0,  "#ECEAE0"),
    ("env_floor_b",     "迷宫-薄荷信号砖", 4, 1,  "#CFE8D2"),
    ("env_wall_a",      "迷宫-晴空浅灰壁", 4, 2,  "#D8E0E8"),
    ("env_wall_trim",   "迷宫-天蓝金属框", 4, 3,  "#6EA9D8"),
    ("env_signal",      "迷宫-荧光信号线", 4, 4,  "#7CE875"),
    ("env_chest_gold",  "迷宫-宝箱金",     4, 5,  "#F3C44E"),
    ("env_chest_wood",  "迷宫-宝箱木",     4, 6,  "#B37B54"),
    ("env_door",        "迷宫-捷径门蓝",   4, 7,  "#5B7BC0"),
    ("env_shadow",      "迷宫-冷紫阴影",   4, 8,  "#586382"),
    ("env_fog_grey",    "迷宫-视野外中灰", 4, 9,  "#7A8294"),
]


class Chu2uSettings(bpy.types.PropertyGroup):
    project_root: bpy.props.StringProperty(
        name="Project Root",
        subtype="DIR_PATH",
        default=r"D:\Unity_ProjectGame\Chu2uDungeon",
    )
    export_category: bpy.props.EnumProperty(
        name="Export Folder",
        items=[
            ("Characters", "Characters (主角)", "Assets/_Project/Art/Characters"),
            ("Companions", "Companions (粉丝/敌我通用)", "Assets/_Project/Art/Companions"),
            ("Environment", "Environment (迷宫建筑)", "Assets/_Project/Art/Environment"),
            ("Enemies", "Enemies (特殊/FOE)", "Assets/_Project/Art/Enemies"),
        ],
        default="Environment",
    )


def get_palette_path(context):
    root = bpy.path.abspath(context.scene.chu2u_settings.project_root)
    return os.path.join(root, "UnityProject", "Assets", "_Project", "Art", "Palettes", "Palette_Master.png")


def ensure_palette_material(context):
    mat_name = "M_Chu2u_Palette"
    mat = bpy.data.materials.get(mat_name)
    if mat is None:
        mat = bpy.data.materials.new(name=mat_name)
        mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()

    out = nt.nodes.new("ShaderNodeOutputMaterial")
    out.location = (400, 0)
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.location = (100, 0)
    if "Roughness" in bsdf.inputs:
        bsdf.inputs["Roughness"].default_value = 0.85
    if "Specular IOR Level" in bsdf.inputs:
        bsdf.inputs["Specular IOR Level"].default_value = 0.15

    tex = nt.nodes.new("ShaderNodeTexImage")
    tex.location = (-250, 0)
    tex.interpolation = "Closest"

    pal_path = get_palette_path(context)
    if os.path.isfile(pal_path):
        img = bpy.data.images.load(pal_path, check_existing=True)
        tex.image = img

    nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    return mat


class CHU2U_OT_AssignPaletteMaterial(bpy.types.Operator):
    bl_idname = "chu2u.assign_palette_material"
    bl_label = "Assign Palette Material"
    bl_options = {"REGISTER", "UNDO"}

    def execute(self, context):
        mat = ensure_palette_material(context)
        count = 0
        for obj in context.selected_objects:
            if obj.type == "MESH":
                obj.data.materials.clear()
                obj.data.materials.append(mat)
                count += 1
        self.report({"INFO"}, f"Assigned {mat.name} to {count} mesh(es).")
        return {"FINISHED"}


class CHU2U_OT_SetSwatchUV(bpy.types.Operator):
    bl_idname = "chu2u.set_swatch_uv"
    bl_label = "Apply Swatch UV"
    bl_options = {"REGISTER", "UNDO"}

    row: bpy.props.IntProperty(default=0)
    col: bpy.props.IntProperty(default=0)
    swatch_name: bpy.props.StringProperty(default="")

    def execute(self, context):
        obj = context.active_object
        if obj is None or obj.type != "MESH":
            self.report({"WARNING"}, "Select a Mesh object first.")
            return {"CANCELLED"}

        u = (self.col + 0.5) / GRID_COLS
        v = 1.0 - (self.row + 0.5) / GRID_ROWS

        if context.mode == "EDIT_MESH":
            bm = bmesh.from_edit_mesh(obj.data)
            uv_layer = bm.loops.layers.uv.verify()
            changed = 0
            for f in bm.faces:
                if f.select:
                    for loop in f.loops:
                        loop[uv_layer].uv = (u, v)
                    changed += 1
            bmesh.update_edit_mesh(obj.data)
            self.report({"INFO"}, f"Mapped {changed} selected face(s) to {self.swatch_name} ({u:.3f}, {v:.3f}).")
        else:
            mesh = obj.data
            if not mesh.uv_layers:
                mesh.uv_layers.new(name="UVMap")
            uv_data = mesh.uv_layers.active.data
            for loop in uv_data:
                loop.uv = (u, v)
            mesh.update()
            self.report({"INFO"}, f"Mapped entire mesh to {self.swatch_name}.")
        return {"FINISHED"}


class CHU2U_OT_SnapPivotBottomCenter(bpy.types.Operator):
    bl_idname = "chu2u.snap_pivot_bottom_center"
    bl_label = "Pivot to Bottom Center (0,0,0)"
    bl_options = {"REGISTER", "UNDO"}

    def execute(self, context):
        if context.mode != "OBJECT":
            bpy.ops.object.mode_set(mode="OBJECT")
        for obj in context.selected_objects:
            if obj.type != "MESH":
                continue
            bpy.context.view_layer.objects.active = obj
            bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
            verts_world = [obj.matrix_world @ v.co for v in obj.data.vertices]
            if not verts_world:
                continue
            min_x = min(v.x for v in verts_world)
            max_x = max(v.x for v in verts_world)
            min_y = min(v.y for v in verts_world)
            max_y = max(v.y for v in verts_world)
            min_z = min(v.z for v in verts_world)
            bottom_center = Vector(((min_x + max_x) * 0.5, (min_y + max_y) * 0.5, min_z))
            saved_cursor = context.scene.cursor.location.copy()
            context.scene.cursor.location = bottom_center
            bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
            obj.location = Vector((0.0, 0.0, 0.0))
            context.scene.cursor.location = saved_cursor
        self.report({"INFO"}, "Snapped origin to bottom-center and moved to world (0,0,0).")
        return {"FINISHED"}


class CHU2U_OT_SpawnScaleGuides(bpy.types.Operator):
    bl_idname = "chu2u.spawn_scale_guides"
    bl_label = "Spawn 2m Cell & Height Guides"
    bl_options = {"REGISTER", "UNDO"}

    def execute(self, context):
        col_name = "_Chu2u_ScaleGuides"
        col = bpy.data.collections.get(col_name)
        if col is None:
            col = bpy.data.collections.new(col_name)
            context.scene.collection.children.link(col)

        def make_wire_box(name, size_xyz, loc_xyz):
            old = bpy.data.objects.get(name)
            if old:
                bpy.data.objects.remove(old, do_unlink=True)
            bpy.ops.mesh.primitive_cube_add(size=1.0, location=loc_xyz)
            o = context.active_object
            o.name = name
            o.scale = size_xyz
            o.display_type = "WIRE"
            o.hide_render = True
            for c in list(o.users_collection):
                c.objects.unlink(o)
            col.objects.link(o)

        # 1 Dungeon Cell = 2m x 2m x 2m
        make_wire_box("GUIDE_Cell_2x2x2m", (2.0, 2.0, 2.0), (0.0, 0.0, 1.0))
        # Chibi Chu2u (~1.8-head big-head chibi height = 1.35m) & Standard height (1.52m)
        make_wire_box("GUIDE_Chu2u_Chibi_135cm", (0.76, 0.56, 1.35), (0.0, 0.0, 0.675))
        make_wire_box("GUIDE_Chu2u_152cm", (0.70, 0.50, 1.52), (-0.9, 0.0, 0.76))
        # Ally Mascot (0.65m) vs Regular Enemy (1.30m) vs Looming Giant FOE (2.15m)
        make_wire_box("GUIDE_AllyCat_65cm", (0.65, 0.65, 0.65), (-1.8, 0.0, 0.325))
        make_wire_box("GUIDE_EnemyCat_130cm", (1.30, 1.30, 1.30), (1.6, 0.0, 0.65))
        make_wire_box("GUIDE_FoeCat_215cm", (1.95, 1.95, 2.15), (3.5, 0.0, 1.075))
        self.report({"INFO"}, "Spawned 2m cell, Chibi Chu2u (1.35m), Ally (0.65m), Enemy (1.30m) & Giant FOE (2.15m) scale guides.")
        return {"FINISHED"}


class CHU2U_OT_ExportUnityFBX(bpy.types.Operator):
    bl_idname = "chu2u.export_unity_fbx"
    bl_label = "Export Selected to Unity FBX"

    def execute(self, context):
        sel = [o for o in context.selected_objects if o.type in {"MESH", "ARMATURE"}]
        if not sel:
            self.report({"WARNING"}, "Select at least one Mesh or Armature to export.")
            return {"CANCELLED"}
        root = bpy.path.abspath(context.scene.chu2u_settings.project_root)
        cat = context.scene.chu2u_settings.export_category
        out_dir = os.path.join(root, "UnityProject", "Assets", "_Project", "Art", cat)
        os.makedirs(out_dir, exist_ok=True)
        fname = f"{context.active_object.name}.fbx"
        out_path = os.path.join(out_dir, fname)

        bpy.ops.export_scene.fbx(
            filepath=out_path,
            use_selection=True,
            object_types={"ARMATURE", "MESH"},
            global_scale=1.0,
            apply_unit_scale=True,
            apply_scale_options="FBX_SCALE_ALL",
            axis_forward="-Z",
            axis_up="Y",
            bake_space_transform=True,
            mesh_smooth_type="FACE",
            add_leaf_bones=False,
        )
        self.report({"INFO"}, f"Exported Unity FBX: {out_path}")
        return {"FINISHED"}


class CHU2U_PT_MainPanel(bpy.types.Panel):
    bl_label = "Chu2uDungeon Tools"
    bl_idname = "CHU2U_PT_MainPanel"
    bl_space_type = "VIEW_3D"
    bl_region_type = "UI"
    bl_category = "Chu2u"

    def draw(self, context):
        layout = self.layout
        s = context.scene.chu2u_settings
        layout.prop(s, "project_root")

        box = layout.box()
        box.label(text="1. Scale & Pivot Helpers", icon="GRID")
        box.operator("chu2u.spawn_scale_guides", icon="CUBE")
        box.operator("chu2u.snap_pivot_bottom_center", icon="PIVOT_BOUNDBOX")

        box2 = layout.box()
        box2.label(text="2. Palette UV Swatches", icon="COLOR")
        box2.operator("chu2u.assign_palette_material", icon="MATERIAL")
        grid = box2.grid_flow(columns=2, even_columns=True, align=True)
        for sid, label, row, col, _hex in SWATCHES:
            op = grid.operator("chu2u.set_swatch_uv", text=label)
            op.row = row
            op.col = col
            op.swatch_name = label

        box3 = layout.box()
        box3.label(text="3. Unity FBX Export", icon="EXPORT")
        box3.prop(s, "export_category")
        box3.operator("chu2u.export_unity_fbx", icon="FILE_3D")


CLASSES = (
    Chu2uSettings,
    CHU2U_OT_AssignPaletteMaterial,
    CHU2U_OT_SetSwatchUV,
    CHU2U_OT_SnapPivotBottomCenter,
    CHU2U_OT_SpawnScaleGuides,
    CHU2U_OT_ExportUnityFBX,
    CHU2U_PT_MainPanel,
)


def register():
    for cls in CLASSES:
        bpy.utils.register_class(cls)
    bpy.types.Scene.chu2u_settings = bpy.props.PointerProperty(type=Chu2uSettings)


def unregister():
    del bpy.types.Scene.chu2u_settings
    for cls in reversed(CLASSES):
        bpy.utils.unregister_class(cls)


if __name__ == "__main__":
    register()
