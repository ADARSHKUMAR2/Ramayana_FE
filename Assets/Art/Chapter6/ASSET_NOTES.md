# Chapter 6 character assets

`Jatayu_WoundedProtector.prefab` is an original, stylized game model authored with procedural Unity mesh construction for Project Ayodhya. Its silhouette takes visual direction from the supplied Jatayu reference images, including a hooked raptor beak, warm copper and cream plumage, dark teal flight feathers, wide layered wings, long tail feathers and curved talons. The model is project-created geometry and does not contain third-party model content.

The feather fan is a 4,065-vertex mesh asset. Body and ornament geometry is combined by material. The prefab has six mesh renderers in total, with no detailed mesh collision. Its root sphere trigger is for interaction.

The model is currently stylized low-poly geometry, without a skinned rig or authored flight animation. Chapter 6's cinematic moves and rotates Jatayu during the flight sequence. It is an in-game prototype, not a final realistic production character.

## Pushpak Vimana

`PushpakaVimana_source.blend` is the editable Blender 5.3 source and opens to a model-only scene. `PushpakaVimana.fbx` preserves the full-detail export at roughly one million triangles. `PushpakaVimana_Mobile.fbx` is the Chapter 6 runtime version: about 125,000 triangles grouped into eight material renderers, with Ravana and Sita passenger anchors. The runtime export is installed inactive in the Chapter 6 scene and appears for the abduction flight. Its camera makes an arc around the craft while the passengers remain aligned to their seats.

Run `Tools/Blender/build_pushpaka_vimana.py` from Blender to rebuild both FBX versions from original procedural geometry. The high-detail model draws on the supplied flying-lotus-vimana reference: layered gold petals, a decorated central pavilion and dome, jewel-like lift lenses, and two royal seats. It does not use third-party mesh content.

## Maricha's golden deer

`MarichaGoldenDeer_source.blend` is the editable Blender source and contains the model in a clean, model-only scene. `MarichaGoldenDeer.fbx` is the full-detail export; `MarichaGoldenDeer_Mobile.fbx` is the Unity runtime export at about 52,000 triangles. The mobile model uses 24 material renderers and keeps named pivots for all four legs, knees, and feet so Chapter 6's chase gait can animate them. The `Maricha_GoldenDeer.prefab` keeps the existing health component, invulnerability flow, and chase hitbox while using the new visual.

The model follows the supplied golden-stag reference with an original tapered quadruped silhouette, layered bronze and russet coat, flowing emissive gold markings, a shaped muzzle and ears, branching antlers with luminous tips, and dark hooves. Unity applies shared URP materials for the body, markings, eyes, antlers, and hooves. The source geometry is authored in `Tools/Blender/build_maricha_golden_deer.py`; no third-party mesh content is included.
