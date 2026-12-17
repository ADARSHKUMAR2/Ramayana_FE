---
name: hunyuan3d-2
description: >
  Generates high-resolution textured 3D assets (GLB/OBJ with PBR textures) from text prompts or
  reference images using Tencent Hunyuan3D-2 (Tencent-Hunyuan/Hunyuan3D-2) for Unity. Use when
  creating 3D props, characters, statues, weapons, or environment assets with Hunyuan3D-2.
---

# Hunyuan3D-2 (Tencent-Hunyuan/Hunyuan3D-2)

Two-stage 3D generation pipeline: **Hunyuan3D-DiT** (shape/geometry) + **Hunyuan3D-Paint** (high-res PBR texture synthesis).

## Setup & Installation

```bash
git clone https://github.com/Tencent-Hunyuan/Hunyuan3D-2.git
cd Hunyuan3D-2
pip install -r requirements.txt
pip install -e .
```

## Core Workflow

1. **Image-to-3D / Text-to-3D:**
   - Run the Gradio app (`python gradio_app.py`) or Python inference (`hy3dgen.shapegen` + `hy3dgen.texgen`) to generate `.glb` / `.obj` meshes.
   - Use clean, front-facing or turnaround reference images with plain backgrounds for best geometry.
2. **Optimize for Unity (URP):**
   - Decimate high-poly output in Blender (e.g., `5k–25k` tris for props, `15k–40k` tris for characters).
   - Ensure `1m` real-world scale, Y-up orientation, and pivot at feet/base (`y = 0`).
3. **Import into Unity:**
   - Save `.glb` / `.fbx` + textures under `Assets/Art/Props/` or `Assets/Art/Characters/`.
   - Assign **Universal Render Pipeline/Lit** materials using the generated albedo, metallic/smoothness, and normal maps.

## Pairing

- For rigged characters, pass the generated mesh through **`unirig`** (`VAST-AI-Research/UniRig`) to auto-rig before importing into Unity as Humanoid/Generic.
