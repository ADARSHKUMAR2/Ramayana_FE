---
name: map-anything
description: >
  Reconstructs metric 3D geometry, camera poses, and depth maps from single or multi-view images
  using Meta's MapAnything (facebookresearch/map-anything), and exports meshes/point clouds for
  Unity or Blender. Use when turning reference photos or multi-view environment shots into 3D
  scenes, blocking out levels from images, or working with facebookresearch/map-anything.
---

# MapAnything (facebookresearch/map-anything)

Universal feed-forward metric 3D reconstruction from one or more RGB images (with optional depth/pose/intrinsics).

## Setup & Installation

```bash
git clone https://github.com/facebookresearch/map-anything.git
cd map-anything
conda create -n mapanything python=3.10 -y && conda activate mapanything
pip install -e .
```

## Core Workflow

1. **Prepare inputs:** Gather 1+ RGB images (e.g., environment reference photos or multi-angle captures) in a folder.
2. **Run inference:**
   - Use the provided Python API / demo scripts (`scripts/demo_infer.py` or `mapanything.models.MapAnything.from_pretrained(...)`) to predict per-view metric 3D point maps, depth, and camera poses.
3. **Export for Unity:**
   - Export reconstructed point clouds / meshes as `.ply`, `.obj`, or `.glb`.
   - If exporting `.ply`, convert/remesh in Blender to `.fbx` or `.glb` with clean scale (`1 unit = 1m`) and UVs before importing into `Assets/Art/Environment/`.
4. **Unity Import:**
   - Place exported `.fbx`/`.glb` in `Assets/Art/Environment/`, verify scale and normals, and generate colliders or use as greybox/environment reference.

## Tips

- Metric scale works best with consistent focal lengths or known camera intrinsics.
- For game environments, decimate/retopologize dense reconstructed meshes before adding `MeshCollider`s in Unity.
