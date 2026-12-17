---
name: poly-haven
description: >
  Discovers, downloads, and imports CC0 HDRIs, PBR texture sets, and 3D models from Poly Haven
  (github.com/Poly-Haven / api.polyhaven.com) into Unity URP projects. Use when sourcing free CC0
  skyboxes/HDRIs, ground/stone/wood PBR materials, or environment props.
---

# Poly Haven (github.com/Poly-Haven)

CC0 public-domain 3D assets, PBR textures, and HDRIs via the [Poly Haven API](https://api.polyhaven.com) and [Poly-Haven](https://github.com/Poly-Haven) tools.

## Quick API Fetch (Python / curl)

```bash
# List assets by type: hdris | textures | models
curl -s "https://api.polyhaven.com/assets?t=textures" | head -c 500

# Get download URLs for a specific asset (e.g. aerial_rocks_02)
curl -s "https://api.polyhaven.com/files/aerial_rocks_02"
```

## Unity URP Import Workflow

1. **HDRIs (`.exr` / `.hdr`):**
   - Place in `Assets/Art/Lighting/`, set **Texture Shape** to `Cube` (Latitude-Longitude), and assign to a `Skybox/Panoramic` or `Skybox/Cubemap` material in **Lighting -> Environment -> Skybox Material**.
2. **PBR Textures (`1k` or `2k` PNG/JPG):**
   - Download `diff` (Albedo -> `_BaseMap`), `nor_gl` (Normal -> `_BumpMap`, mark **Normal map** in TextureImporter), `rough` / `arm` (Smoothness/AO).
   - Use **Universal Render Pipeline/Lit** materials.
3. **3D Models (`.gltf` / `.fbx`):**
   - Place in `Assets/Art/Environment/` with their textures and generate prefabs under `Assets/Prefabs/Environment/`.
