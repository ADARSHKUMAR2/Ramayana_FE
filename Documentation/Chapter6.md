# Chapter 6 — The Golden Deception

Open `Assets/Scenes/Chapter6_GoldenDeception.unity`. The campaign includes this scene as Chapter 6 and the scene is enabled in Build Settings.

## Play sequence

1. Speak with Sita at the hermitage using the existing interaction binding.
2. Follow the golden deer south. It waits if Rama falls behind. At the last clearing, strike it with an arrow.
3. Watch Maricha's deception, Lakshmana's departure, Ravana's arrival and the aerial abduction sequence.
4. Return to the hermitage.
5. Inspect the ornaments on the southern path.
6. Find Jatayu southwest of the path and finish his dialogue.

The existing chapter completion and replay screens handle progression. The new objective enum values are appended so existing serialized objective values keep their meaning.

## Editing

Select `Chapter6_Story` to adjust the pursuit speed, following distance, camera shot duration, actors and waypoint references. The cinematic canvas is authored in the scene. Character and canvas prefabs are in `Assets/Art/Chapter6`.

The chapter builder copies Chapter 5's environment into a new scene. It refuses to overwrite an existing Chapter 6 scene. It registers the quest, chapter and build entry. It does not rebuild or save Chapter 5.

## Scope and art status

This is a playable first version. The deer and wounded Jatayu use original stylized procedural geometry. Jatayu has broad layered feather meshes, a hooked beak, a feathered chest, long tail feathers and talons. The Jatayu model remains low-poly and unrigged. Deer legs and cinematic flight use procedural motion. Final skinned character models, performance capture, voice acting, bespoke music and combat choreography are future art work. See [Chapter 6 asset notes](../Assets/Art/Chapter6/ASSET_NOTES.md). Ravana's ascetic disguise is described in the caption, while his existing royal model is shown. The abduction uses staged actor movement and camera pans.

## Verification

Unity compiled the new scripts. Editor Play Mode checks exercised Sita's dialogue, the deer pursuit and vulnerability gate, the damage-to-cutscene transition, the hermitage trigger, clue dialogue, Jatayu dialogue and 6/6 quest completion. These checks use scripted movement and damage, rather than a complete keyboard-controlled playthrough. Replay initialization was checked for 0/6 objectives and visible starting actors. Chapter 6 remains unlocked locally for review, with the test completion flag removed.
