# Chapter 6 character assets

`JatayuEagle_source.blend` is the editable, model-only Blender source. `JatayuEagle.fbx` is the detailed export, and `JatayuEagle_Mobile.fbx` is the Chapter 6 runtime version at about 72,240 triangles across ten material groups. The mobile model uses original geometry shaped around the supplied Jatayu reference: broad raised wings with layered coverts and flight feathers, a tawny head, hooked beak, strong body, long tail and curved talons. It does not contain third-party model content.

`Jatayu_WoundedProtector.prefab` now uses the mobile FBX as its visual child. Its root keeps the existing dialogue component and interaction trigger, so the Chapter 6 conversation and cinematic root movement remain attached. The model has no skinned rig or independent wing animation; the existing cinematic moves and rotates the root.

Use Unity's `Project Ayodhya > Install Blender Jatayu Model` menu item to reapply the FBX to the open Chapter 6 scene and save the prefab. Exit Play Mode first. The Blender build script is `Tools/Blender/build_jatayu_eagle.py`.

## Pushpak Vimana

`PushpakaVimana_source.blend` is the editable Blender 5.3 source and opens to a model-only scene. `PushpakaVimana.fbx` preserves the full-detail export at roughly one million triangles. `PushpakaVimana_Mobile.fbx` is the Chapter 6 runtime version: about 125,000 triangles grouped into eight material renderers, with Ravana and Sita passenger anchors. The runtime export is installed inactive in the Chapter 6 scene and appears for the abduction flight. Its camera makes an arc around the craft while the passengers remain aligned to their seats.

Run `Tools/Blender/build_pushpaka_vimana.py` from Blender to rebuild both FBX versions from original procedural geometry. The high-detail model draws on the supplied flying-lotus-vimana reference: layered gold petals, a decorated central pavilion and dome, jewel-like lift lenses, and two royal seats. It does not use third-party mesh content.

## Maricha's golden deer

`MarichaGoldenDeer_source.blend` is the editable Blender source and contains the model in a clean, model-only scene. `MarichaGoldenDeer.fbx` is the full-detail export; `MarichaGoldenDeer_Mobile.fbx` is the Unity runtime export at about 50,500 triangles. The mobile model keeps named pivots for all four legs, knees, and feet so Chapter 6's chase gait can animate them. The `Maricha_GoldenDeer.prefab` keeps the existing health component, invulnerability flow, and chase hitbox while using the new visual.

The model follows the supplied golden-stag reference with an original tapered quadruped silhouette, a warm brown coat, shaped muzzle and ears, branching antlers with gold tips, and dark hooves. The bright orange cheek, flank, neck, crown, and tail lines were removed. Unity applies shared URP materials for the body, eyes, antlers, and hooves. The source geometry is authored in `Tools/Blender/build_maricha_golden_deer.py`; no third-party mesh content is included.
