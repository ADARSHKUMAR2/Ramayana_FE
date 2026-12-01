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

The game will draw inspiration from the Ramayana, a living epic with multiple textual, regional and oral traditions.

Before finalizing the story, select the specific tradition or source material being adapted. Research character motivations, names, relationships, clothing, symbols and major events. Clearly distinguish original gameplay inventions from tradition-derived material.

## **4.2 Proposed Story Structure**

[PM Modi - Character Life Simulation by Jabali AI](https://images.openai.com/static-rsc-4/Qz9pr7d8sHQxdLcUnTVvff-mfEP5e8t0doJKlLfSstToZNygdHxTrE8loO6nXo6Rrj0a_OO1pwHBI4N3-YhZYTYtIAzYjec6bu1feUYf40Q9buFM5Po3vPuah58GbI4-1WtweRmf_Aor7sfDM803RzQEWdyRZ52_5iurndevwRY?purpose=inline)

**Chapter 1 — The Beginning**

Introduce Rama, the setting, the controls and the immediate objective. Establish the tone and give players a reason to explore.

[Ancient civilization 3D stylized bundle](https://images.openai.com/static-rsc-4/DUQwDCpmWwmiM-rqkZc2RtfJpMyy2ZfpAbHzoAxE82vl6HpDQNpbtOFOVPt0rQqysY_uOky25SEvrv59XEFkDJOEUd7C1UNL5zoPrgUzYerpJ2gOPNvCVEd12BcIjU1T3c361MnCFFk22PifK79YqdfDwzhwg7s8aP9vi2Y5koQ?purpose=inline)

**Chapter 2 — Forest Trials**

Explore wilderness, investigate disturbances, solve environmental puzzles and face escalating threats.

[Temple Run 2 Free Download For Pc - Temple Run Online](https://images.openai.com/static-rsc-4/tsqRwYJ1gX_QXdDb1APHmnHxul5xXOw0PtcLqaJbDn4x1_ZpS5J6-nmUn53VAuGR-tZayE6MqvG6DsXGWHI72ASmC5T8G_G4qFfbFvmnczIj8DBJuKfMHLjtrGchwAEggAY6vjBADnbYlGyE6vgcZEagE5OTVoYQSNBCSnK9MMM?purpose=inline)

**Chapter 3 — The Wider Journey**

Expand the adventure with new locations, relationships, quests, moral challenges and enemy types.

[POLYGON - Dark Fortress Pack - Art by Synty](https://images.openai.com/static-rsc-4/zRhBzhiDGh28a85-mf7ndxh_b6Yim_oqr1UMwN1cyp40zqBDJF6cZSnxf4ZvL-aQQFPe7wsOhR_x4R5Vv8hqWhixf45ZjKsHP8pp_n_u8_h311nqQPELmrQlOSj6UDF4b5zi4eIzfL5zMAyi9t4j-PxLdMKJkNb32E2cO5s5KO8?purpose=inline)

**Chapter 4 — The Lanka Campaign**

A possible later major arc with new environments, allies, large encounters and a climactic story. This is long-term scope, not part of the initial prototype.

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