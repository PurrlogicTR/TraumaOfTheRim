# Voxel tooling (headless Blender)

Proof-of-concept pipeline for building voxel props in plain Python and exporting
them through `bpy` (Blender as a Python module) to `.blend`, `.glb` and
MagicaVoxel `.vox`. Not loaded by RimWorld; intended for rendering sprites later.

```
pip install bpy          # Blender 5.0 as a module, Python 3.11
python voxel_demo.py     # builds voxel_desk.{blend,glb,vox}
python render.py         # Workbench CPU render -> voxel_desk.png
```
