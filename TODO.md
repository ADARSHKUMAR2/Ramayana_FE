# Project Ayodhya — Vertical Slice TODO

Tracking progress for the 20–30 minute vertical slice (**Forest of Trials**) based on `GDD.md`.

---

## M0 — Pre-Production & Project Setup
- [x] Initialize Git repository and push clean root commit
- [x] Create `.gitignore` for Unity + macOS/VS Code
- [x] Set up `Assets/Source/` folder structure (`Player`, `Combat`, `Enemies`, `Interaction`, `UI`, `Audio`, `Quests`)
- [x] Set up `Assets/Art/`, `Assets/Prefabs/`, `Assets/Scenes/`, `Assets/Audio/`
- [x] Verify URP settings and color palette references
- [x] Create `TestArena.unity` for character, animation, and combat testing

---

## M1 — Character Proof (Rama)
- [ ] Collect visual references and define Rama's color palette
- [ ] Model Rama base body, face, hair, and clothing in Blender (5,000–10,000 tris target)
- [ ] Model separate bow, arrow, and quiver (500–2,000 tris combined)
- [ ] Clean geometry, apply transforms, and export neutral-pose FBX
- [ ] Auto-rig in Mixamo and download starter animations (Idle, Walk, Run, Jump, Aim/Fire, Hit, Defeat)
- [ ] Import into Unity, configure Humanoid Avatar, and test deformations in `TestArena.unity`
- [ ] Attach bow and quiver to character sockets

---

## M2 — Movement & Archery Prototype
- [ ] Set up Unity Input System with event-driven input handling
- [ ] Implement `PlayerController` (Walk, Run, Jump, Grounded state)
- [ ] Implement `CameraController` (smooth follow, mouse orbit, wall/tree collision, over-the-shoulder aim shift)
- [ ] Implement `PlayerCombat` (aim mode, reticle, camera-based aim direction, arrow spawning, cooldowns)
- [ ] Implement `Projectile` (arrow prefab, collider, configurable speed/damage, single-hit detection, impact feedback)
- [ ] Test movement + archery against a target dummy in `TestArena.unity`

---

## M3 — Combat Sandbox
- [x] Implement `Health` component (health state, hit reaction, defeat event)
- [ ] Implement `EnemyBrain` FSM (`Idle/Patrol → Detect → Approach/Attack → Recover → Return/Defeated`)
- [ ] Add telegraphed attack wind-up, active window, and recovery cooldowns
- [ ] Create Basic Hostile enemy prefab and test combat loop in `TestArena.unity`
- [ ] *(Optional)* Add Ranged Hostile or Trial Guardian variation

---

## M4 — Forest Blockout (Forest of Trials)
- [ ] Create `ForestSlice.unity` scene
- [ ] Block out the 5 zones:
  - [ ] Forest entrance (movement tutorial & atmosphere)
  - [ ] Riverbank (landmark & optional route)
  - [ ] Hermitage clearing (safe narrative space)
  - [ ] Ancient mechanism (puzzle area)
  - [ ] Encounter clearing (main combat area)
- [ ] Place environmental storytelling details and 3–5 landmarks
- [ ] Implement and test the environmental puzzle (clear clues + success state, no softlocks)

---

## M5 — Vertical Slice Integration
- [x] Add ScriptableObject definitions for campaign, chapter, quest, and objective story data
- [ ] Migrate *The Disturbance in the Forest* from legacy QuestManager fields to its QuestDefinition asset
- [ ] Add CampaignProgressionManager to advance chapters and quests sequentially
- [x] Implement `Interactable` system (inspect clues/lore, activate mechanisms, collect discoveries)
- [x] Implement `QuestManager` for *The Disturbance in the Forest*
- [ ] Add 2 optional discoveries (e.g., hidden viewpoint + lore object)
- [ ] Implement `UIManager`:
  - [ ] HUD (health, current objective, aim reticle, interaction prompts)
  - [ ] Main Menu, Pause Menu, Settings (volume, sensitivity, graphics, window mode), Checkpoint Restart, Quit
- [ ] Implement `AudioFeedback` (ambient layers + bow, impact, enemy, puzzle, and quest cues)
- [ ] Connect beginning, middle, and ending sequence
- [ ] Implement `GuestLoginService` (`Assets/Source/Network/`) + MongoDB BE (`POST /api/auth/guest`) for guest player tracking

---

## M6 — Polish & Release QA
- [ ] Profile foliage-heavy areas and main combat encounter
- [ ] Verify Character QA (no mesh defects, clean deformations, sockets aligned)
- [ ] Verify Gameplay QA (no stuck spots, no puzzle softlocks, clean checkpoint restart)
- [ ] Build standalone PC prototype and test end-to-end without developer assistance
- [ ] Gather playtest feedback against GDD Acceptance Criteria
