# **PROJECT AYODHYA**

## **Game Design Document (GDD) — Version 1.0**

Genre: Third-person action-adventure · Engine: Unity · Visual style: Low-poly stylized 3D · Budget: Free tools · Initial target: 20–30 minute vertical slice

This is the copy-ready GDD for your Ramayana-inspired open-world game. It is designed around a solo developer learning 3D character creation, using Blender, Mixamo and Unity, and building a polished playable slice before attempting the full open world.

*Project Ayodhya is a provisional working title, not a finalized game name.*

# **1. Executive Summary**

## **1.1 High Concept**

Project Ayodhya is a third-person, open-world action-adventure inspired by the Ramayana. Players explore mythological landscapes, master archery, solve environmental puzzles, encounter enemies, discover ancient landmarks and progress through a story centered on courage, duty, loyalty and responsibility.

The game will use a stylized low-poly art direction to create a distinctive visual identity while keeping production feasible for a beginner indie developer.

## **1.2 Vision**

Create an immersive Indian mythological adventure that combines:

- Exploration of forests, rivers, settlements, temples and other mythic locations.
- Responsive third-person movement and archery.
- Environmental puzzles and hidden discoveries.
- Memorable characters and story-driven encounters.
- A visually distinctive world built with optimized assets.
- A scalable architecture that allows future regions and quests to be added gradually.

## **1.3 Initial Development Goal**

The first milestone is **a polished 20–30 minute playable vertical slice**, not a complete open world.

The slice should demonstrate the core experience through one playable character, one compact forest region, a simple quest, one puzzle, one enemy encounter and a meaningful ending.

## **1.4 Design Pillars**

1. **Mythological authenticity:** Research the chosen Ramayana tradition and treat important characters and symbols respectfully.
2. **Purposeful exploration:** Every area should reward curiosity through clues, discoveries, landmarks or encounters.
3. **Skill-based action:** Archery, positioning, timing and observation should matter.
4. **Readable low-poly visuals:** Clear silhouettes, strong color palettes and distinctive environments.
5. **Solo-developer feasibility:** Reuse assets and systems, limit scope and prioritize playable milestones.

# **2. Game Overview**

| Category                            | Design                                                              |
| ----------------------------------- | ------------------------------------------------------------------- |
| Working title                       | Project Ayodhya                                                     |
| Genre                               | Third-person action-adventure                                       |
| Setting                             | A fictionalized mythic world inspired by the Ramayana               |
| Camera                              | Third-person follow camera                                          |
| Visual style                        | Stylized low-poly 3D                                                |
| Core mechanic                       | Archery combined with exploration and puzzles                       |
| Engine                              | Unity, with URP proposed                                            |
| Modeling                            | Blender                                                             |
| Auto-rigging and starter animations | Mixamo                                                              |
| Initial platform                    | Windows PC prototype                                                |
| Multiplayer                         | Not planned for the initial version                                 |
| Game mode                           | Single-player                                                       |
| Monetization                        | Undecided; no monetization systems in the prototype                 |
| Target audience                     | Fans of exploration, action-adventure, mythology and stylized games |

The final platform, commercial model, release date and game title remain open decisions until the prototype has been tested.

# **3. Target Audience**

## **3.1 Primary Audience**

- Players interested in Indian mythology and epic storytelling.
- Players who enjoy third-person exploration and light combat.
- Fans of archery, environmental puzzles and adventure games.
- Players looking for a visually distinctive alternative to conventional fantasy settings.

## **3.2 Gameplay Accessibility**

The game should be approachable for players who are not experienced with difficult action games.

Combat should communicate enemy intentions clearly. Puzzles should provide discoverable clues. Optional challenges can offer additional difficulty without blocking the main story.

## **3.3 Player Experience Goals**

The player should feel:

- Curious while exploring the world.
- Powerful but not invincible during combat.
- Rewarded for observing environmental details.
- Connected to the characters and their journey.
- Motivated to discover what lies beyond the current region.

# **4. Narrative and Story Design**

## **4.1 Narrative Approach**

The game draws inspiration from the Ramayana, a living epic with multiple textual, regional and oral traditions. Before finalizing chapter scripts, character motivations, relationships, clothing, symbols, or major events, select and research the specific tradition or source material being adapted. Clearly distinguish tradition-derived material from original gameplay inventions.

## **4.2 Proposed Campaign Structure — 15 Chapters**

The following is the current high-level campaign roadmap. The chapter sequence is a design proposal and must be checked against the selected Ramayana tradition before it is treated as definitive. Story events and gameplay elements are deliberately distinguished: **gameplay elements below are original design recommendations, not events prescribed by the source texts.**

### **Act I — The Prince of Ayodhya**

| Chapter | Story focus | Gameplay identity | Chapter ending |
| --- | --- | --- | --- |
| **1 — The Prince of Ayodhya** | Introduce Rama, Ayodhya, his family, and his sense of duty. | Palace exploration, movement and interaction onboarding, archery practice, and meeting key characters. | Rama is invited to accompany sage Vishvamitra. |
| **2 — The Sage's Mission** | Rama and Lakshmana accompany Vishvamitra and encounter threats to the sages' rituals. | Forest navigation, archery challenges, hermitage defense, and a first major combat encounter. | The brothers are invited to Mithila. |
| **3 — The Bow of Mithila** | Rama reaches Mithila, encounters Sita's story, and participates in the bow challenge. | Festival-city exploration, character conversations, a skill-based bow challenge, and a cinematic wedding sequence. | The story returns to Ayodhya and sets up succession and exile. |
| **4 — The Path of Exile** | The succession crisis leads to Rama accepting exile; Sita and Lakshmana accompany him. | Travel beyond the city, forest trails, basic supplies, and optional conversation choices. | Ayodhya's familiar setting gives way to the wilderness. |

### **Act II — The Forest and the Turning Point**

| Chapter | Story focus | Gameplay identity | Chapter ending |
| --- | --- | --- | --- |
| **5 — Life in the Forest** | Establish forest life and the relationships among Rama, Sita, and Lakshmana. | Compact forest exploration, visits to sages, hidden paths, and hermitage defense. | An encounter with Surpanakha escalates the conflict. |
| **6 — The Golden Deer** | The deer draws Rama away; deception culminates in Sita's abduction by Ravana. | Tracking, changing terrain, clue-following, return to an altered hermitage, and investigation. | Rama follows the trail from the empty hermitage to Jatayu, who tells him Ravana carried Sita south. |

### **Act III — Allies and the Search**

| Chapter | Story focus | Gameplay identity | Chapter ending |
| --- | --- | --- | --- |
| **7 — Ravana – The Rise of Dashanan** | Ravana arrives in golden Lanka with Sita. A flashback reveals his ambition, penance and devotion to Lord Shiva. | Play as Ravana at Mount Kailash, complete trials and unlock divine abilities through Chandrahasa training. | Ravana rejects Vibhishana's warning. Sita's faith in Ashok Vatika leads back to Shri Ram's journey toward Kishkindha. |
| **8 — The Alliance of Kishkindha** | Rama meets Hanuman and Sugriva; their alliance becomes central to the search. | Mountain exploration, a trust-building trial, and a mission involving Sugriva and Vali, handled according to the selected tradition. | The vanara forces begin searching for Sita. |
| **9 — The Great Leap** | Hanuman's search party reaches the ocean, and Hanuman prepares to cross it. | Dedicated Hanuman sequence with traversal challenges, leaps, aerial movement, and hazards. | Hanuman reaches Lanka; introduce his distinct playable abilities. |
| **10 — The Garden of Ashoka & Lanka Dahan** | Hanuman delivers Rama's ring, accepts Sita's Chudamani and faces Ravana in court. Vibhishana defends the messenger. Sita prays for the fire to spare him. | Infiltrate the garden, break free and leap across the military quarter. Ignite five military roofs, open two water channels and escape the watch. | Hanuman sees the grove and Vibhishana's home safe, cools his tail in the sea, checks on Sita and flies back to Rama. Chapter 11 opens with the handover. |

**Chapter 7 scene flow — Ravana – The Rise of Dashanan**

The chapter runs **12–16 minutes**, including 6 minutes of storytelling and 6–10 minutes of playable flashback. The player controls Ravana in scenes 3 and 4.

| Scene | Format | Duration | Story and player experience |
| --- | --- | --- | --- |
| **1 — Arrival in Lanka** | Cinematic | 1 minute | Follow Ravana and Sita aboard the Pushpak Vimaan over the ocean. As the craft clears the cliffs, the camera pulls back for the first aerial reveal of Lanka's golden towers and royal palace. |
| **2 — The Origins of Dashanan** | Storytelling | 2 minutes | A flashback traces Ravana's pursuit of knowledge, his growing ambition and the years of penance he undertakes in devotion to Lord Shiva. The sequence ends at the foot of Mount Kailash. |
| **3 — The Power of Ravana** | Interactive gameplay | 3–5 minutes | Take control of Ravana and attempt to lift Mount Kailash. When Lord Shiva pins the mountain in place, the trial shifts from a feat of strength to an act of devotion. Ravana offers a hymn and comes face to face with Shiva. |
| **4 — The Divine Sword** | Combat gameplay | 3–5 minutes | Lord Shiva grants Ravana the divine sword Chandrahasa. In a fictional training sequence, complete trials to unlock Ravana's divine combat abilities, then combine them in a final challenge. |
| **5 — The Warning** | Dialogue cinematic | 2 minutes | Return to the present in Lanka's royal court. Vibhishana urges his brother to return Goddess Sita and spare Lanka the consequences of his decision. Ravana hears him out and refuses. |
| **6 — Hope in Ashok Vatika** | Ending cinematic | 1 minute | In the quiet garden, Goddess Sita remains steadfast in her faith in Shri Ram. The camera slowly rises through the canopy to the sky, then descends beneath the same sky to find Shri Ram continuing his search toward Kishkindha. |

### **Act IV — The War for Lanka**

| Chapter | Story focus | Gameplay identity | Chapter ending |
| --- | --- | --- | --- |
| **11 — The Bridge to Lanka** | Rama's allies prepare to reach Lanka. | Coordination, route activation, resource-light construction, and defending workers from interruptions. | The army crosses toward Lanka. |
| **12 — The Gates of Lanka** | The conflict expands into a major war with confrontations involving different warriors. | Combat arenas, ally protection, objective-based encounters, and mini-bosses. | The central confrontation draws nearer. |
| **13 — The Final Battle** | Build toward Rama's confrontation with Ravana and the resolution of the war. | Multi-stage boss encounter using readable attacks, movement, archery, and ally support. | Victory leads into emotional resolution, not only a victory screen. |

### **Act V — The Return**

| Chapter | Story focus | Gameplay identity | Chapter ending |
| --- | --- | --- | --- |
| **14 — The Return to Ayodhya** | The return from Lanka and restoration of Rama's place in Ayodhya. | Calmer travel, character conversations, and revisiting locations from the opening. | Ayodhya welcomes the returning heroes. |
| **15 — The Coronation** | Rama and Sita's return culminates in the coronation and establishment of Rama's rule. | Cinematic finale, character-arc resolution, revisiting key locations, and optional epilogue. | Close the main campaign; selected later episodes may form a separate story arc. |

### **4.2.1 Chapter Gameplay Variety**

The production goal is to avoid repeating the same walk-combat-cutscene loop in every chapter. Each chapter should have a clear gameplay identity and introduce mechanics only when the production can support them.

| Chapter type | Main gameplay | Candidate mechanic |
| --- | --- | --- |
| Ayodhya | Exploration and dialogue | Interactions and quests |
| Vishvamitra's mission | Archery and defense | Aim, shoot, and target selection |
| Forest exile | Exploration | Discoverable paths and clues |
| Golden Deer | Tracking and investigation | Track following and evidence inspection |
| The Rise of Dashanan | Playable Ravana flashback | Mount Kailash trials and divine ability unlocks through Chandrahasa training |
| Kishkindha | Traversal and encounters | Climbing and environmental challenges |
| Hanuman in Lanka | Stealth and agility | Enemy awareness and hiding |
| Bridge to Lanka | Objective-based teamwork | Resource gathering and defense |
| Battle for Lanka | Combat | Enemy patterns and ally objectives |
| Final battle | Boss fight | Multi-stage combat |
| Return and coronation | Narrative exploration | Revisiting places and story resolution |

Not every chapter needs combat. A significant discovery or memorable stealth sequence can carry a chapter just as effectively as a boss fight. New mechanics such as climbing, aerial movement, stealth, or resource gathering remain candidate systems, not commitments, until they are prototyped and scoped.

### **4.2.2 Recommended Chapter Loop**

1. **Story introduction:** Establish why the player is here and the chapter's emotional context.
2. **Exploration and objectives:** Discover locations, clues, and characters.
3. **Main challenge:** Deliver a chapter-specific combat encounter, puzzle, stealth section, or traversal challenge.
4. **Story payoff:** Present a revelation, encounter, or turning point.
5. **Reward and transition:** Record progress, unlock the next chapter, and lead into the next story stage.

### **4.2.3 Production Scope**

The 15-chapter roadmap is the long-term narrative vision, not the initial production commitment. The first playable deliverable remains the small Forest of Trials vertical slice described below. Build the campaign framework for expansion, but validate one complete chapter/quest loop before producing the entire story.

### **4.2.4 Chapter 1 — The Prince of Ayodhya: Chapter Plan**

**Role in the campaign:** Introduce Rama and Ayodhya, establish the themes of duty and responsibility, teach the player the basic interaction and archery controls, and end with the invitation that leads into Chapter 2. This is a future full-campaign chapter; it is not part of the initial Forest of Trials vertical-slice scope.

**Narrative status:** The beats below follow the current campaign proposal. Names, relationships, specific events, visual symbols, and dialogue must be checked against the Ramayana tradition selected for the adaptation. Gameplay tasks are original design recommendations, not source-text events.

**Target experience:** A calm, welcoming introductory chapter lasting approximately 15–25 minutes in a later campaign build. Prioritize legible spaces, character introductions, and a memorable transition over combat or a large explorable city.

**Player-facing sequence:**

1. **Opening — Ayodhya and Rama:** Establish the location and introduce Rama through a short cinematic or authored in-engine sequence. Keep exposition brief; let the city and character behavior convey the tone.
2. **Explore the palace courtyard:** Give the player control in a compact, visually readable palace/courtyard environment. Teach movement, camera control, and the interaction prompt through one safe interaction.
3. **Meet the royal household:** Guide Rama to a small number of important characters selected after source research. Use short conversations that establish relationships and Rama’s sense of duty. Avoid a large dialogue tree in the first implementation.
4. **Archery practice:** Introduce aim, reticle, and fire controls at a safe training range. Use stationary targets, clear success feedback, and no health risk. This is a gameplay tutorial, not a claim about a canonical event.
5. **Optional discovery:** Place one optional inscription, viewpoint, or environmental detail that rewards exploration without blocking progress. Research its cultural meaning before final art or text is written.
6. **Story payoff — Vishvamitra’s invitation:** Conclude with the proposed invitation for Rama to accompany Vishvamitra. Confirm the exact framing against the selected tradition.
7. **Chapter completion:** Mark the chapter complete, update campaign progress, and offer Continue. Unlock Chapter 2 only when its scene and content are ready.

**Main objective sequence (provisional):**

| Order | Objective | Completion condition | Required? |
| --- | --- | --- | --- |
| 1 | Explore the palace courtyard | Reach the designated courtyard area | Yes |
| 2 | Meet the selected royal characters | Complete the required introductory conversations | Yes |
| 3 | Complete archery practice | Hit the required training targets | Yes |
| 4 | Receive Vishvamitra’s invitation | Complete the closing story interaction/sequence | Yes |
| Optional | Discover an Ayodhya landmark or lore detail | Inspect the optional discovery | No |

Treat these names and conditions as production placeholders until Chapter 1 writing is reviewed against the chosen source.

**Initial environment scope:** One compact palace courtyard, a short connecting walkway, a small interaction area, and a safe archery range. Do not build the entire city for this chapter’s first playable pass. Use a limited prop set, strong landmarks, and a guided route.

**Required content:** Rama; a small set of source-checked supporting characters; one palace/courtyard environment; training targets; one optional discovery; a short opening and closing sequence; chapter/quest HUD updates; and a chapter-end transition. Placeholder character models and simple dialogue presentation are acceptable during blockout.

**Acceptance checks:** A first-time player can move through the guided route, understand interaction and archery controls, complete required objectives in order, skip the optional discovery without blocking progress, and recognize the invitation as the transition to the next chapter. No combat encounter is required in Chapter 1.

**Production gate:** Finalize dialogue, character depictions, and tradition-sensitive events only after choosing and researching the source tradition. Prototype movement, interactions, and archery in the existing test environment before building a polished palace scene.

## **4.3 Vertical-Slice Story**

The first playable section follows this sequence:

1. Rama enters a forest trail.
2. The player learns movement, jumping and camera controls.
3. A disturbance blocks the main route.
4. The player discovers a clue or environmental detail.
5. A simple puzzle opens the way forward.
6. An enemy encounter tests aiming and combat.
7. Rama reaches an ancient landmark and completes the objective.
8. A short ending sequence establishes the next stage of the adventure.

## **4.4 Tone**

The narrative should be adventurous, earnest and respectful. Avoid treating all versions of the epic as identical or making unsupported historical or religious claims.

# **5. World Design and Open-World Structure**

## **5.1 World Philosophy**

The long-term vision is an interconnected world with distinct regions, landmarks, settlements, wilderness, secrets and quests.

However, the initial region should be small and carefully authored. A compact, detailed environment is preferable to a large map containing mostly empty space.

## **5.2 First Region: Forest of Trials**

The initial region contains five zones.

| Zone               | Purpose                                 | Main assets                                 |
| ------------------ | --------------------------------------- | ------------------------------------------- |
| Forest entrance    | Teach movement and establish atmosphere | Trees, rocks, trail and foliage             |
| Riverbank          | Provide a landmark and optional route   | Water, reeds, stones and roots              |
| Hermitage clearing | Provide a safe narrative space          | Hut, firepit, baskets and props             |
| Ancient mechanism  | Introduce the puzzle                    | Pillars, symbols and interactive objects    |
| Encounter clearing | Host the main combat encounter          | Cover rocks, terrain and enemy spawn points |

## **5.3 Exploration Mechanics**

The player can:

- Walk, run and jump through the environment.
- Inspect clues and lore objects.
- Discover optional paths and hidden locations.
- Interact with mechanisms and objects.
- Aim and shoot arrows at targets.
- Discover landmarks that hint at the larger world.

## **5.4 World Navigation**

For the first slice, use environmental landmarks, lighting, natural path framing and a short objective indicator.

A full map, minimap, fast travel and region-completion UI can be introduced only when the world becomes large enough to need them.

## **5.5 Environmental Storytelling**

Use environmental details to communicate history and atmosphere:

- Abandoned camps and broken carts.
- Old stone carvings and weathered pillars.
- Shrines and carefully researched decorative motifs.
- Animal tracks and signs of recent activity.
- Damaged structures and traces of previous encounters.

Each detail should contribute to the world, story or gameplay rather than exist only as decoration.

# **6. Core Gameplay Loop**

The central gameplay loop is:

#### **1**

### **Explore**

Navigate the environment and discover landmarks.

#### **2**

### **Observe**

Notice clues, hazards, enemies or alternate routes.

#### **3**

### **Choose**

Select a path, tactic or interaction.

#### **4**

### **Act**

Use archery, movement, puzzles or combat.

#### **5**

### **Resolve**

Complete the encounter or unlock the route.

#### **6**

### **Discover**

Receive story information, access or optional rewards.

This loop should remain the foundation of quests, encounters and exploration.

# **7. Player Character: Rama**

## **7.1 Character Concept**

Rama is the first playable character and the reference model for the rest of the character pipeline.

The design should be recognizable at gameplay distance, with clear body proportions, a readable face and a strong archer silhouette.

## **7.2 Visual Design**

- Human-like proportions suitable for humanoid animation.
- Stylized low-poly face with clear eyes and eyebrows.
- Dark hair formed from large, sculpted clumps.
- Traditional clothing appropriate to the chosen adaptation.
- A restrained set of jewelry and decorative details.
- A separate bow, arrow and quiver.
- Flat colors with minimal textures.

## **7.3 Initial Character Budget**

| Property           | Starting target                          |
| ------------------ | ---------------------------------------- |
| Body and clothing  | 5,000–10,000 triangles                   |
| Bow and quiver     | 500–2,000 triangles combined             |
| Material slots     | Approximately 3–5                        |
| Texture resolution | 512–1024 px when textures are needed     |
| Rig                | Humanoid                                 |
| Initial LODs       | One; add more if profiling requires them |

These are starting targets rather than hard technical limits. Test the model's appearance, deformation and performance in Unity.

## **7.4 Character Production Pipeline**

1. Collect references and define the color palette.
2. Create a basic body using Blender primitives.
3. Refine proportions and create the face.
4. Add clothing, hair and large ornaments.
5. Separate the bow and quiver from the body.
6. Clean the geometry and apply transforms.
7. Export a neutral-pose FBX.
8. Upload the character to Mixamo for automatic rigging.
9. Download idle, walk, run, jump and placeholder attack animations.
10. Import the rig into Unity and configure the Humanoid Avatar.
11. Attach the bow and quiver to appropriate character sockets.
12. Test movement, aiming and animation in a simple scene.
13. Improve details only after the model works reliably.

## **7.5 Supporting Characters**

The future roster may include Lakshmana, Hanuman, Ravana, allies, sages, villagers and enemy types, depending on the selected story.

Do not produce the entire roster at once. Build Rama first, document the process and reuse the workflow.

# **8. Movement and Camera**

## **8.1 Movement**

The initial movement set includes:

- Idle.
- Walk.
- Run.
- Jump.
- Aim.
- Fire arrow.
- Basic attack or defensive action.
- Hit reaction.
- Defeat animation.

Advanced climbing, swimming, horseback travel and complex traversal are deferred.

## **8.2 Camera**

Use a third-person follow camera positioned behind and slightly above Rama.

Requirements:

- Smooth camera movement.
- Mouse-controlled camera rotation.
- Collision handling near walls and trees.
- A slightly shifted over-the-shoulder view while aiming.
- Clear visibility of the target and projectile direction.
- Adjustable camera sensitivity.

Avoid excessive camera shake and frequent camera clipping.

## **8.3 PC Control Proposal**

| Action         | Input                          |
| -------------- | ------------------------------ |
| Move           | WASD                           |
| Camera         | Mouse                          |
| Jump           | Space                          |
| Aim bow        | Right mouse button             |
| Fire arrow     | Left mouse button while aiming |
| Interact       | E                              |
| Optional dodge | Left Shift or Ctrl             |
| Pause          | Esc                            |

Inputs should eventually be remappable. Implement the essential controls before adding optional mechanics.

# **9. Combat and Archery**

## **9.1 Combat Philosophy**

Combat should reward accuracy, timing, positioning and observation.

The player should be able to understand why an attack succeeded or failed. Enemy attacks should have visible or audible warning cues.

## **9.2 Archery System**

The bow is the signature gameplay mechanic.

Expected behavior:

1. The player enters aim mode.
2. The camera shows an aiming reticle.
3. The game calculates an aim direction from the camera.
4. The arrow spawns at a bow or hand socket.
5. The projectile travels toward the target.
6. A collision triggers damage and impact feedback.
7. The target reacts and updates its health state.

The first prototype can use unlimited arrows to avoid unnecessary inventory complexity.

## **9.3 Projectile Requirements**

- A dedicated arrow prefab.
- A collider and projectile movement component.
- Collision detection against enemies and the environment.
- Damage applied only once per valid hit.
- A visible impact response.
- A configurable projectile speed and damage value.

## **9.4 Melee and Defense**

A simple melee attack or defensive action can serve as a fallback when enemies approach.

A basic attack should have three stages:

1. Wind-up.
2. Active attack window.
3. Recovery.

Complex combo chains should wait until the core combat loop is proven.

## **9.5 Initial Enemy Types**

| Enemy                     | Behavior                                          | Design purpose           |
| ------------------------- | ------------------------------------------------- | ------------------------ |
| Basic hostile             | Approaches and attacks with a readable wind-up    | Teaches combat           |
| Ranged hostile (optional) | Maintains distance and launches a slow projectile | Tests movement and cover |
| Trial guardian (optional) | Stronger opponent with clear attack patterns      | Provides a climax        |

## **9.6 Enemy AI**

Use a simple finite-state machine:

`Idle/Patrol → Detect → Approach or Attack → Recover → Return/Defeated`

Enemies should use attack cooldowns and telegraphed actions. They should not deal damage instantly at the beginning of an attack animation.

# **10. Quests and Puzzles**

## **10.1 Quest Design**

The first slice should contain one main quest and two optional discoveries.

The main quest should teach the essential mechanics naturally as the player progresses.

## **10.2 Example Quest**

**Quest: The Disturbance in the Forest**

- Follow the trail.
- Investigate the blocked route.
- Discover a clue.
- Solve the ancient mechanism.
- Enter the encounter clearing.
- Defeat the hostile threat.
- Reach the landmark and complete the objective.

Optional discoveries can include a hidden viewpoint and a lore object.

## **10.3 Puzzle System**

The first puzzle should use one simple mechanic, such as:

- Aligning symbols according to a clue.
- Activating objects in a particular sequence.
- Shooting visible targets with arrows.
- Activating a mechanism using nearby objects.

The puzzle should communicate its rules through environmental clues and show a clear success state.

## **10.4 Progression**

The initial game should focus on narrative progression and player skill.

Defer these systems:

- XP and character levels.
- Skill trees.
- Crafting.
- Equipment rarity.
- Large inventories.
- Complex weapon statistics.

They add significant implementation and balancing work without being necessary to prove the core experience.

# **11. World Rewards and Interactions**

## **11.1 Interactions**

The initial interaction system should support:

- Inspecting objects.
- Reading inscriptions or lore.
- Activating mechanisms.
- Interacting with simple NPCs if required.
- Collecting a small number of optional discoveries.

## **11.2 Reward Types**

- A new story clue.
- Access to the next area.
- An environmental animation or visual response.
- An optional discovery.
- A new landmark or view.

Rewards should make the player feel that their exploration mattered.

# **12. Art Direction**

## **12.1 Overall Style**

The game uses a stylized low-poly visual approach, with deliberate shapes and limited materials.

The goal is not to imitate photorealistic AAA games. The goal is to build a cohesive world with a recognizable visual identity.

## **12.2 Color Palette**

Proposed palette:

- Deep forest greens.
- Warm earth and sandstone colors.
- River blues.
- Muted cloth colors.
- Restrained gold accents.
- Stronger contrast for interactive objects.

## **12.3 Environment Assets**

The initial environment kit should include:

- Several tree trunk shapes.
- A small selection of canopy clusters.
- Rocks and boulders in different sizes.
- Roots, grasses and ground patches.
- River stones and reeds.
- A small hut or hermitage.
- Ancient pillars and decorative stonework.
- A limited collection of interactive props.

Reuse and recombine these assets to create variation.

## **12.4 Lighting**

Use lighting, fog and environment composition to create depth before adding expensive geometry.

Keep important landmarks visible and make the main route understandable without relying entirely on UI markers.

# **13. Audio Design**

## **13.1 Environmental Audio**

The forest should include subtle layers of:

- Wind.
- Birds.
- Leaves.
- Distant water.
- Environmental ambience.
- Location-specific transitions.

## **13.2 Gameplay Audio**

Important cues include:

- Bow draw.
- Arrow release.
- Arrow impact.
- Enemy attack warning.
- Enemy hit reaction.
- Puzzle activation.
- Puzzle completion.
- Quest completion.

## **13.3 Music**

Use original compositions or properly licensed music. Do not assume that traditional recordings or existing soundtrack material are free to reuse.

Music should support exploration and tension without overpowering gameplay feedback.

# **14. UI and UX Design**

## **14.1 HUD**

The initial HUD should contain:

- Player health.
- Current objective.
- Aiming reticle while using the bow.
- Contextual interaction prompts.

Avoid filling the screen with unnecessary statistics.

## **14.2 Menus**

The prototype should include:

- Main menu.
- Pause menu.
- Settings.
- Resume.
- Restart or checkpoint retry.
- Quit.

## **14.3 Settings**

Minimum settings:

- Master volume.
- Music volume.
- Mouse sensitivity.
- Graphics quality.
- Window mode.

## **14.4 Accessibility**

- Clear text contrast.
- Adjustable camera sensitivity.
- Adjustable audio levels.
- Subtitles for important dialogue.
- No puzzle instructions that rely on color alone.
- A way to reduce or disable excessive camera shake.
- Remappable controls in a later milestone.

# **15. Technical Architecture**

## **15.1 Engine**

Use Unity, with the Universal Render Pipeline (URP) as the proposed rendering pipeline.

Keep the implementation simple and modular. Avoid introducing dependencies that do not provide a clear benefit.

## **15.2 Main Systems**

| System           | Responsibility                              |
| ---------------- | ------------------------------------------- |
| PlayerController | Movement, jumping and grounded state        |
| CameraController | Follow camera, rotation and aiming view     |
| PlayerCombat     | Bow aiming, projectile firing and cooldowns |
| Projectile       | Movement, collision and damage application  |
| Health           | Health state and defeat behavior            |
| EnemyBrain       | Detection, movement and attacks             |
| Interactable     | Interaction range and action handling       |
| QuestManager     | Objective progress and completion           |
| AudioFeedback    | Gameplay sound cues                         |
| UIManager        | HUD, menus and prompts                      |

Keep these systems separate so each can be tested independently.

## **15.3 Project Folder Structure**

```
Assets/
├── Art/
│   ├── Characters/
│   │   └── Rama/
│   ├── Environment/
│   │   └── Forest/
│   ├── Props/
│   └── Materials/
├── Audio/
├── Prefabs/
│   ├── Player/
│   ├── Enemies/
│   └── Interactables/
├── Scenes/
│   ├── Boot.unity
│   ├── ForestSlice.unity
│   └── TestArena.unity
├── Scripts/
│   ├── Player/
│   ├── Combat/
│   ├── Enemies/
│   ├── Interaction/
│   └── UI/
└── UI/
```

## **15.4 Technical Principles**

- Use version control from the beginning.
- Keep source files and exported assets separate.
- Create a test scene for character rigs, animations and projectiles.
- Use prefabs for repeated objects.
- Test in Unity after each major asset export.
- Profile the actual build rather than optimizing by guesswork.
- Keep a backup before changing the working character rig.

## **15.5 Save System**

For the first slice, a checkpoint restart is sufficient.

Persistent saves, complex quest-state serialization and world-state persistence can be implemented after the game grows beyond a short prototype.

# **16. Asset Production Pipeline**

## **16.1 Free Tools**

| Tool                | Purpose                                      | Cost                                      |
| ------------------- | -------------------------------------------- | ----------------------------------------- |
| Blender             | Modeling, mesh cleanup and export            | ₹0                                        |
| Mixamo              | Humanoid auto-rigging and starter animations | ₹0 under applicable terms                 |
| Unity               | Gameplay, animation and rendering            | ₹0 if covered by applicable license terms |
| Krita (optional)    | Texture painting                             | ₹0                                        |
| Audacity (optional) | Editing owned or licensed audio              | ₹0                                        |

Always review current licensing terms, especially for commercial use and asset redistribution.

## **16.2 Character Export Workflow**

1. Create the model in Blender.
2. Apply rotation and scale.
3. Ensure the character is in a neutral pose.
4. Export a clean FBX.
5. Upload it to Mixamo.
6. Complete automatic rigging.
7. Download the rigged character.
8. Download animations using the same skeleton.
9. Import the model into Unity.
10. Configure the model as Humanoid.
11. Assign animation clips to the same Avatar.
12. Preview the animations and fix deformation problems.
13. Attach the bow and quiver separately.
14. Test the character in a gameplay scene.

## **16.3 Initial Performance Targets**

These are provisional targets for the first version:

- Rama body and clothing: 5,000–10,000 triangles.
- Bow and quiver: 500–2,000 triangles combined.
- Three to five character material slots where practical.
- One LOD initially.
- Small textures where needed.
- No cloth simulation in the first prototype.
- Limited real-time shadows on dense foliage.

Performance depends on more than triangle count. Materials, skinning, foliage overdraw, lighting and shadow cost must also be tested.

# **17. Vertical Slice Specification**

## **17.1 Content Targets**

| Component                | Target              |
| ------------------------ | ------------------- |
| Playable character       | Rama                |
| Region                   | One compact forest  |
| Main quest               | One                 |
| Optional discoveries     | Two                 |
| Puzzle                   | One                 |
| Basic enemy type         | One                 |
| Optional enemy variation | One                 |
| Main encounter           | One                 |
| Landmarks                | Three to five       |
| Target playtime          | 20–30 minutes       |
| Game mode                | Single-player       |
| Release target           | Standalone PC build |

## **17.2 Acceptance Criteria**

The vertical slice is considered ready for external playtesting when:

1. A new player can start and complete the main objective without developer assistance.
2. Rama can move, jump, aim and fire arrows reliably.
3. At least one enemy can detect the player, attack, take damage and be defeated.
4. The puzzle communicates its rules and has a clear success state.
5. The environment contains meaningful optional discoveries.
6. The slice has a recognizable beginning, middle and ending.
7. The standalone build runs reliably on the target development PC.
8. No blocker bugs remain in the main gameplay path.

# **18. Production Roadmap**

The following estimates assume a beginner solo developer working part-time. They are planning estimates, not guaranteed deadlines.

| Milestone               | Deliverable                                 | Estimated time |
| ----------------------- | ------------------------------------------- | -------------- |
| M0 — Pre-production     | References, scope and project structure     | 1–3 days       |
| M1 — Character proof    | Rama blockout, rig and basic animations     | 1–2 weeks      |
| M2 — Movement prototype | Camera, movement, jumping and bow firing    | 1–2 weeks      |
| M3 — Combat sandbox     | Enemy AI, health and combat feedback        | 1–2 weeks      |
| M4 — Forest blockout    | Main route, landmark and puzzle placeholder | 1–2 weeks      |
| M5 — Vertical slice     | Main quest, environment, UI and encounter   | 2–4 weeks      |
| M6 — Polish             | Bug fixing, performance and playtesting     | 1–3 weeks      |

The phases may overlap. Learning Blender, custom animation, technical problems and rework can increase the total time.

## **18.1 Recommended Work Routine**

- Define one small deliverable per session.
- Test in Unity after asset and gameplay changes.
- Reserve time for bug fixing and backups.
- Capture short gameplay clips to evaluate readability.
- Do not expand the map until the current route is enjoyable and stable.

# **19. Quality Assurance**

## **19.1 Character QA**

- No holes or severe mesh defects.
- No major clothing intersections.
- Humanoid Avatar maps correctly.
- Shoulders, elbows, knees and hips deform properly.
- Bow and quiver remain attached correctly.
- Animations do not cause severe stretching.

## **19.2 Gameplay QA**

- Movement and camera behave consistently.
- The player cannot become permanently stuck.
- Projectiles collide and apply damage correctly.
- Enemies do not attack continuously without recovery.
- The puzzle can be completed without a softlock.
- The objective updates at the correct times.
- Restarting does not preserve incorrect encounter states.

## **19.3 Performance QA**

- Profile the forest's most foliage-heavy area.
- Test the largest encounter.
- Check material and shadow costs.
- Test a standalone build.
- Remove unnecessary scene objects and assets.
- Optimize only after identifying actual bottlenecks.

## **19.4 Release QA**

Before releasing a demo:

- Test startup, pause, resume and quit.
- Test the complete main quest.
- Test restart and defeat behavior.
- Check audio and UI readability.
- Verify licenses for third-party assets.
- Confirm that no placeholder content or debug controls remain unintentionally visible.

# **20. Risks and Mitigation**

| Risk                                        | Impact      | Mitigation                                                     |
| ------------------------------------------- | ----------- | -------------------------------------------------------------- |
| Open-world scope becomes too large          | Very high   | Freeze the first slice and expand only after testing           |
| Character modeling takes too long           | High        | Start with simple meshes and flat materials                    |
| Auto-rigging fails                          | High        | Use clean geometry and a neutral pose; test early              |
| Bow animations look unconvincing            | Medium/high | Use placeholders first, then create a custom sequence          |
| World looks generic                         | Medium      | Define a distinctive palette, silhouettes and landmarks        |
| Foliage causes performance problems         | High        | Profile early and reduce overdraw and unnecessary shadows      |
| Adaptation creates cultural inconsistencies | High        | Choose a tradition and review important depictions             |
| Asset licensing is unclear                  | High        | Track asset sources and verify commercial-use rights           |
| Business model remains uncertain            | Medium      | Validate the demo and audience before locking commercial plans |

# **21. Budget and Cost Plan**

The initial development plan uses free tools.

| Expense                          | Initial budget                              |
| -------------------------------- | ------------------------------------------- |
| Blender                          | ₹0                                          |
| Mixamo                           | ₹0 under applicable terms                   |
| Unity                            | ₹0 if eligible under the applicable license |
| Krita                            | ₹0                                          |
| Audacity                         | ₹0                                          |
| Modeling and animation tutorials | ₹0 using free resources                     |
| **Initial software budget**      | **₹0**                                      |

This excludes hardware, internet, electricity, marketing, optional contractors and any future publishing fees. Free software does not eliminate the time cost of learning and production.

## **21.1 Spending Rule**

Do not purchase assets or commission characters before the core loop works.

First prove that Rama can move, aim, shoot, solve a puzzle and complete an encounter. Spend money only when you can identify a specific limitation that free tools cannot reasonably solve.

# **22. Success Metrics**

The initial prototype should be evaluated using practical measures rather than downloads alone.

- Can first-time players complete the slice?
- Do they understand the controls without extensive explanation?
- Is archery enjoyable and responsive?
- Does the environment encourage exploration?
- Is the puzzle understandable and satisfying?
- Are there any major camera, rigging or performance problems?
- Can the developer create and integrate another humanoid character using the same workflow?
- Do playtesters express interest in exploring another region?

Collect feedback from a small number of players and use it to prioritize the next milestone.

# **23. Decisions Still to Be Finalized**

The following decisions should remain open until the prototype provides useful evidence.

1. Final game title and branding.
2. Exact Ramayana source tradition and story boundaries.
3. Final platform targets: PC, mobile or console.
4. Full-world map size and chapter count.
5. Combat depth and enemy variety.
6. Whether the final game is premium, free or uses another commercial model.
7. Voice acting and language support.
8. Final release date and production budget.

Do not commit to a huge world map or a large character roster before validating the first slice.

# **24. Immediate Action Plan**

Start with these six tasks in order:

### **01**

**Set up the project**

Create the Unity project, source control and test scene.

### **02**

**Build Rama**

Model the basic body and clothing in Blender.

### **03**

**Prove the rig**

Get a successful Mixamo rig and basic animations.

### **04**

**Implement movement**

Add third-person movement, camera and jumping.

### **05**

**Add archery**

Create a bow prop, projectile and target dummy.

### **06**

**Build the forest slice**

Block out the route, puzzle and encounter, then playtest.

## **Final Design Principle**

**Build a small adventure that feels complete before building a large world that feels empty.**

The first objective is not to recreate every location or event in the Ramayana. It is to prove that the character, archery, exploration, puzzles and atmosphere work together in a compelling playable experience. Once that foundation is solid, each additional region, character and quest can build on a tested production pipeline.
