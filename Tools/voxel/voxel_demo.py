"""Build a small voxel model (a therapy desk, 16x8x10) with plain Python,
then export it through bpy to .blend and .glb, and write a MagicaVoxel .vox."""
import struct, bpy, bmesh

# --- 1. voxel grid: dict[(x,y,z)] = palette index ---------------------------
PALETTE = {1: (0.55, 0.35, 0.18, 1), 2: (0.85, 0.80, 0.70, 1), 3: (0.2, 0.2, 0.25, 1)}
vox = {}
for x in range(16):
    for y in range(8):
        vox[(x, y, 5)] = 1                     # desk top
for (x, y) in [(0, 0), (15, 0), (0, 7), (15, 7)]:
    for z in range(5):
        vox[(x, y, z)] = 1                     # legs
for x in range(5, 9):
    for y in range(2, 6):
        vox[(x, y, 6)] = 2                     # notepad
for x in range(11, 13):
    for z in range(6, 10):
        vox[(x, 4, z)] = 3                     # lamp pole
for x in range(10, 14):
    for y in range(3, 6):
        vox[(x, y, 10)] = 3                    # lamp head

# --- 2. mesh: one cube face per exposed voxel side (greedy enough for demo) --
FACES = [((1,0,0), [(1,0,0),(1,1,0),(1,1,1),(1,0,1)]), ((-1,0,0), [(0,0,0),(0,0,1),(0,1,1),(0,1,0)]),
         ((0,1,0), [(0,1,0),(0,1,1),(1,1,1),(1,1,0)]), ((0,-1,0), [(0,0,0),(1,0,0),(1,0,1),(0,0,1)]),
         ((0,0,1), [(0,0,1),(1,0,1),(1,1,1),(0,1,1)]), ((0,0,-1), [(0,0,0),(0,1,0),(1,1,0),(1,0,0)])]

bpy.ops.wm.read_factory_settings(use_empty=True)
mesh = bpy.data.meshes.new("VoxelDesk")
bm = bmesh.new()
mats = {}
for idx, rgba in PALETTE.items():
    m = bpy.data.materials.new(f"vox_{idx}"); m.diffuse_color = rgba
    m.use_nodes = True; m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = rgba
    mats[idx] = m
mat_slot = {idx: i for i, idx in enumerate(PALETTE)}
for (x, y, z), c in vox.items():
    for n, quad in FACES:
        if (x+n[0], y+n[1], z+n[2]) in vox:
            continue
        verts = [bm.verts.new((x+dx, y+dy, z+dz)) for dx, dy, dz in quad]
        f = bm.faces.new(verts); f.material_index = mat_slot[c]
bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-4)
bm.to_mesh(mesh); bm.free()
obj = bpy.data.objects.new("VoxelDesk", mesh)
for idx in PALETTE: obj.data.materials.append(mats[idx])
bpy.context.scene.collection.objects.link(obj)
obj.scale = (0.1, 0.1, 0.1)   # 1 voxel = 10 cm

bpy.ops.wm.save_as_mainfile(filepath="voxel_desk.blend")
bpy.ops.export_scene.gltf(filepath="voxel_desk.glb", export_format="GLB")

# --- 3. MagicaVoxel .vox (importable in Blender via the MagicaVoxel addon) ---
def chunk(cid, content, children=b""):
    return cid + struct.pack("<ii", len(content), len(children)) + content + children
size = chunk(b"SIZE", struct.pack("<iii", 16, 8, 11))
xyzi = chunk(b"XYZI", struct.pack("<i", len(vox)) + b"".join(struct.pack("<BBBB", x, y, z, c) for (x, y, z), c in vox.items()))
rgba = [(0,0,0,0)] * 256
for i, col in PALETTE.items(): rgba[i-1] = tuple(int(v*255) for v in col)
pal = chunk(b"RGBA", b"".join(struct.pack("<BBBB", *c) for c in rgba))
main = chunk(b"MAIN", b"", size + xyzi + pal)
open("voxel_desk.vox", "wb").write(b"VOX " + struct.pack("<i", 150) + main)
print("voxels:", len(vox), "faces:", len(mesh.polygons))
