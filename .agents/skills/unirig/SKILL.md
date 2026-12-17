---
name: unirig
description: >
  Automatically predicts skeletons and skinning weights for 3D character, creature, and prop
  meshes using UniRig (VAST-AI-Research/UniRig) for Unity Animator workflows. Use when rigging
  static 3D models (.glb/.obj/.fbx), fixing missing bones/weights, or preparing characters for
  Unity Humanoid/Generic animation.
---

# UniRig (VAST-AI-Research/UniRig)

Unified auto-rigging framework that predicts clean hierarchical skeletons and skinning weights for diverse 3D meshes.

## Setup & Installation

```bash
git clone https://github.com/VAST-AI-Research/UniRig.git
cd UniRig
pip install -r requirements.txt
```

## Core Workflow

1. **Prepare mesh:** Export a clean, watertight or manifold static mesh (`.glb`, `.obj`, or `.fbx`) in **T-pose** or **A-pose** facing `+Z` (or convert in Blender).
2. **Run UniRig:**
   - Step 1: Predict skeleton hierarchy (`run.py` / skeleton inference).
   - Step 2: Predict skinning weights (`run.py` / skinning inference) and export rigged `.fbx` / `.glb`.
3. **Verify & Import into Unity:**
   - Inspect bone weights in Blender if needed (check shoulders, hips, and head).
   - Import `.fbx` into `Assets/Art/Characters/<Name>/`.
   - In Unity's **Rig** import tab, set **Animation Type** to **Humanoid** (for bipeds sharing `AnimatorController`s) or **Generic**, click **Apply**, and verify bone mapping.
