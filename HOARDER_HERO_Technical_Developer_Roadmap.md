# HOARDER HERO — VR Developer Roadmap (Unity & Meta Quest)
**Project Implementation & Architectural Blueprints for Developers**

This document serves as the **Technical Developer Roadmap** for *HOARDER HERO*, a realistic VR renovation and cleanup game developed in Unity for the **Meta Quest 2 & Meta Quest 3** (targeting standalone VR). It translates the 14-week client-facing roadmap into concrete, step-by-step technical implementation phases, system designs, architectural decisions, and performance optimization guidelines.

---

## 🏛️ Project Architecture & Technical Stack

To achieve an immersive, realistic aesthetic and stable frame rates (72 FPS on Quest 2, 90 FPS on Quest 3) within the constraints of standalone mobile VR, the developer should adhere to the following tech stack:

### 1. Engine & Rendering
*   **Unity Version:** Unity 2022.3 LTS or 2023.3 LTS (recommended for robust OpenXR and Universal Render Pipeline support).
*   **Render Pipeline:** **Universal Render Pipeline (URP)** with **Forward Rendering**.
*   **Stereo Rendering Mode:** **Single Pass Instanced** (mandatory to reduce draw calls by rendering both eyes in a single pass).
*   **API:** **Vulkan** (primary) with OpenGLES3 fallback. Vulkan provides significant CPU overhead reduction on Meta Quest 2/3.
*   **Lighting:** **Fully Baked Global Illumination** (CPU/GPU Lightmapper) for static environments. Mixed lighting (Subtractive or Shadowmask) for dynamic objects. Real-time lights must be strictly limited (maximum 1-2 real-time directional/punctual lights with real-time shadows disabled or highly optimized).
*   **Texture Compression:** **ASTC 8x8 or 6x6** (for standard items) and **ASTC 4x4** (for highly detailed textures like wall grunge).

### 2. VR & Interaction Frameworks
*   **Unity XR Interaction Toolkit (XRI) 3.0** OR **Meta XR Core SDK (Oculus Integration)**. 
    *   *Recommendation:* **Unity XRI** combined with **Meta XR Interaction SDK (ISDK)** provides the best balance of cross-platform open standards (OpenXR) and high-quality Meta-specific grab physics and hand tracking.
*   **Locomotion:** Teleportation (default for comfort), Snap Turn, and Continuous Smooth Locomotion (with optional vignette/tunnel-vision to prevent motion sickness).

### 3. Core Software Patterns
*   **Event-Driven Architecture:** Use an Event Bus or ScriptableObject-based event architecture (e.g., `GameEvent` listeners) to separate interaction layers from UI and progression tracking.
*   **State Management:** State pattern for game modes (Relax, Timed, Career) and singleton-based Managers (e.g., `LevelManager`, `CurrencyManager`, `ToolManager`).
*   **Networking (Multiplayer):** **Photon Fusion (Shared Mode)** or **Unity Netcode for GameObjects (NGO)**. Photon Fusion is recommended for standalone VR due to its high efficiency, client-side prediction, and seamless state synchronization in Quest builds.

---

## 🗓️ 14-Week Technical Implementation Timeline

```
+---------------------------------------------------------------------------------+
|                                HOARDER HERO TIMELINE                            |
+-------------------+--------------------+--------------------+-------------------+
|  PHASE 1 (W1-W3)  |  PHASE 2 (W4-W8)   |  PHASE 3 (W9-W12)  | PHASE 4 (W13-W14) |
|  Core Prototype  |  Full Systems / L1 | Polish & Multi-OP  | Optimization & QA |
+-------------------+--------------------+--------------------+-------------------+
```

---

### 🔨 Phase 1: Planning & Core Prototype (Weeks 1-3)
**Objective:** Establish the VR project environment, import initial assets, implement basic grabbing/throwing physics, and construct a functional 1-room prototype.

#### **Week 1: Environment Setup & VR Rig Integration**
*   **Task 1.1: Project Configuration**
    *   Create a Unity project using the **URP 3D Template**.
    *   Set build platform to **Android**. Configure Quest settings: Set Texture Compression to ASTC, Color Space to Linear, and Graphics APIs to Vulkan.
    *   Import Unity **XR Plugin Management** and enable **OpenXR**. Add the Meta Quest Feature group.
*   **Task 1.2: VR Player Controller Setup**
    *   Set up an `XR Origin (XR Rig)` with tracked controllers.
    *   Implement **Teleportation Provider** and **Continuous Move Provider** with **Snap Turn**. Add a custom screen-space vignette script linked to movement speed to reduce motion sickness.
    *   Configure Input Action Maps for Meta Quest controllers (Primary buttons, triggers, grips).
*   **Task 1.3: Physics & Hand Colliders**
    *   Set up physical hand representations (hand models) that smoothly match controller positions but stop when colliding with static walls (to prevent players clipping through objects).

#### **Week 2: Core Physics & Object Interaction (Trash & Inventory/Belt)**
*   **Task 2.1: Basic Grab Mechanics**
    *   Create a base prefab class `BaseInteractableItem` inheriting from `XRGrabInteractable`.
    *   Implement realistic physics feedback: configure Mass, Drag, and custom Angular Drag so items feel heavy.
    *   Set up **Haptic Feedback** triggers on grab, hold, and release.
*   **Task 2.2: Trash Bag and Disposal Mechanics**
    *   Create a `TrashBin` and `TrashBag` GameObject with a 3D Trigger Collider.
    *   Write `DisposalZone.cs`: When an item tagged with `Trash` enters the trigger, play a satisfying swoosh/crush audio clip, trigger controller haptics, spawn particle effects (dust/flies dispersing), destroy the item, and trigger `OnTrashDisposed(float mass, int value)` event.
*   **Task 2.3: Player Belt Inventory System (Sockets)**
    *   Attach a dynamic "Utility Belt" that floats below the camera's Y-rotation (chest/waist level).
    *   Implement `XRSocketInteractor` zones on the belt for:
        *   Sponge/Scrubber
        *   Paint Roller
        *   Repair Hammer
        *   Cleaning Tablet (Menu)

#### **Week 3: First Playable Room (Small Bedroom) & Visual Style Test**
*   **Task 3.1: Graybox Room & Collision Mesh**
    *   Model a small 3m x 4m bedroom. Ensure all static geometry (walls, floor, window frames) has static convex Mesh Colliders or Box Colliders.
*   **Task 3.2: Texture & PBR Shader Validation**
    *   Import realistic high-resolution (but optimized) PBR textures (Albedo, Normal, Mask Map containing Metallic/AO/Smoothness). Max texture size: 1024x1024 for small objects, 2048x2048 for walls.
    *   Perform a test bake of static directional lighting using Unity's Progressive Lightmapper. Use Light Probes for dynamic items.
*   **Task 3.3: Basic World-Space UI (Wrist Watch / Tablet)**
    *   Create a Wrist-Mounted World-Space Canvas showing:
        *   Current Room Progress (%)
        *   Active Task (e.g., "Dispose 12 pieces of trash")
        *   In-game Currency ($)
    *   Verify text readability in VR: use **TextMeshPro** with a high-contrast font and a minimum font size of 18pt in world space to avoid pixelation.

---

### 🧱 Phase 2: First Full Level + Core Systems (Weeks 4-8)
**Objective:** Engineer the cleaning, repair, and decoration mechanics, and construct a multi-room Level 1 house with complete save, progression, and tool upgrade systems.

```
       +---------------------------------------------+
       |           CORE GAMEPLAY STATE LOOP          |
       +---------------------------------------------+
                              │
                    [ Player Enters House ]
                              │
                              ▼
                ┌───────────────────────────┐
                │ 1. Cleanup Phase          │ ◄─── (Grab & throw trash to Bag)
                └─────────────┬─────────────┘
                              │
                              ▼
                ┌───────────────────────────┐
                │ 2. Scrub & Wash Phase     │ ◄─── (Remove wall/floor stains)
                └─────────────┬─────────────┘
                              │
                              ▼
                ┌───────────────────────────┐
                │ 3. Repair Phase           │ ◄─── (Hammer/fix broken mesh)
                └─────────────┬─────────────┘
                              │
                              ▼
                ┌───────────────────────────┐
                │ 4. Paint & Renovate Phase │ ◄─── (Paint roller + dynamic color)
                └─────────────┬─────────────┘
                              │
                              ▼
                ┌───────────────────────────┐
                │ 5. Furnish & Decorate     │ ◄─── (Tablet placement UI)
                └─────────────┬─────────────┘
                              │
                              ▼
                     [ Progress = 100% ]
                              │
                              ▼
                 [ Earn Money / Buy Upgrades ]
```

#### **Week 4: Trash Sorting, Item Classification, and Dirt Scrubbing System**
*   **Task 4.1: Trash Sorting Logic**
    *   Create an enum `ItemCategory { Trash, Valuable, Organize, Repair }`.
    *   Add `ItemProperties.cs` to all interactive items.
    *   *Valuables:* Must be placed in a "Sell Box" (giving bonus cash).
    *   *Organize:* Must be placed on designated shelves/zones. Implement a visual "Ghost Mesh" helper that lights up green when the player holds the correct item near its target spot.
*   **Task 4.2: VR Dirt-Scrubbing System (Sponge)**
    *   *Solution:* Use dynamic multi-texturing / vertex color wiping or a Render Texture approach.
    *   *Highly Performant VR Method:* Create a URP shader for stained walls that blends a "Clean Albedo" with a "Dirt Albedo" based on vertex colors (Alpha channel).
    *   Write `ScrubInteractable.cs`: When the sponge's box collider overlaps the dirty wall collider, track the sponge's velocity. If moving above a threshold, paint vertex alpha to `0.0f` dynamically in that vertex radius.
    *   Track the percentage of clean vertex colors. Once vertex alpha average is below 10%, mark the wall segment as "Fully Cleaned". Play a clean sparkle particle FX.

#### **Week 5: Repair, Paint, and Decoration Systems**
*   **Task 5.1: Repair Mechanic (Hammer & Screwdriver)**
    *   Create broken prefabs (e.g., a chair with detached legs, broken cabinet door).
    *   Assign `RepairableObject.cs` to them. It contains reference to the `BrokenMesh` and the `RepairedMesh`.
    *   When the player grabs the `Hammer` and strikes the broken object with a minimum physical speed, register a hit. After 3 hits:
        *   Trigger controller haptic impulse.
        *   Instantiate dust/spark particle FX.
        *   Swap the `BrokenMesh` with the `RepairedMesh`.
        *   Enable full physical functionality (e.g., drawer can now open).
*   **Task 5.2: Wall Painting Mechanic**
    *   Implement a dynamic stencil/decal brush or segmented mesh approach.
    *   *Segmented Approach (Quest friendly):* Divide room walls into logical vertical segments (e.g., 1-meter wide panels).
    *   When the `PaintRoller` loaded with color collides with a segment, lerp the panel's material color towards the active paint color based on contact duration. Once 95% saturated, snap to completed painted state.
*   **Task 5.3: World-Space Furniture Placement (Decorating)**
    *   Create a virtual Tablet PC. When held, pressing trigger opens a UI list of purchaseable furniture.
    *   Selecting an item (e.g., realistic leather sofa) spawns a holographic "Ghost Mesh" attached to the player's right-hand raycast pointer.
    *   The ghost mesh snaps to the floor grid and shows red (invalid placement due to obstacles) or green (valid placement).
    *   Pressing the trigger deducts money from player inventory, replaces the holographic mesh with the solid realistic prefab, and plays a cardboard/plop sound effect.

#### **Week 6: Level 1 Construction (4-Room House Layout)**
*   **Task 6.1: Level Layout & Asset Placement**
    *   Design a realistic 4-room house layout (Kitchen, Living Room, Bedroom, Bathroom).
    *   Scatter 100+ items: 60x Trash items, 20x items needing organizing, 10x broken items, and 10x stained surfaces.
*   **Task 6.2: VR Lighting & Baking Setup**
    *   Configure all static walls, ceilings, and large furniture as `Static`.
    *   Set up ambient lighting (Daylight streaming through windows).
    *   Bake Lightmaps using **GPU Progressive Lightmapper** (Direct, Indirect, and Ambient Occlusion). Ensure shadow maps are high-fidelity but optimized (e.g., 512px or 1024px resolution per lightmap sheet).
    *   Place Light Probe groups throughout the rooms to ensure moving dynamic items and player hands receive realistic lighting and reflections.

#### **Week 7: Money, Progression Tracker, & Save System**
*   **Task 7.1: Real-Time Progression Tracker**
    *   Implement `ProgressionTracker.cs` script.
    *   It listens to events: `OnTrashDisposed`, `OnSurfaceCleaned`, `OnObjectRepaired`, and `OnItemOrganized`.
    *   Calculate Total Progress = `(TrashCleanedCount + SurfaceCleanedCount + RepairedCount + OrganizedCount) / TotalTasksCount`.
    *   Update world-space wrist/hand-tablet canvas sliders in real-time.
*   **Task 7.2: Player Save File System**
    *   Create a serializable class `PlayerProfile`:
        ```csharp
        [System.Serializable]
        public class PlayerProfile {
            public int money;
            public int currentLevelID;
            public List<string> unlockedTools;
            public List<string> purchasedUpgrades;
            public List<int> completedLevels;
        }
        ```
    *   Write `SaveSystem.cs` using **JSON serialization**. Write/read the file to `Application.persistentDataPath/profile.json` to ensure persistence across sessions and Meta Quest system reboots.

#### **Week 8: Tool Upgrades & Interactive Shop System**
*   **Task 8.1: Player Hub Office**
    *   Create a small, cozy office Scene (Player Hub) where players return between jobs.
*   **Task 8.2: Interactive Shop PC/Tablet**
    *   Include a desktop computer with a world-space interaction screen.
    *   Implement a UI to purchase tool upgrades:
        *   *Mega Trash Bag:* Increases trash bag capacity (holds 2x more items before needing replacement).
        *   *Industrial Sponge:* Doubles the cleaning radius of the scrub tool.
        *   *Golden Hammer:* Repairs items in 1 strike instead of 3.
        *   *High-Capacity Paint Roller:* Roller retains paint charge twice as long.
    *   Sync purchased upgrades to the `SaveSystem` and reflect visual tool changes in the player's inventory belt.

---

### 🌐 Phase 3: Polish, More Levels & Features (Weeks 9-12)
**Objective:** Expand content with Level 2 and Level 3, implement multiplayer co-op networking architecture, design game modes, and integrate professional sound and feedback systems.

#### **Week 9: Level 2 & Level 3 Assembly (Medium & Large Houses)**
*   **Task 9.1: Level 2 Design (Medium 2-Story House)**
    *   Create a 2-story suburban layout (6 rooms + backyard).
    *   Introduce multi-level stairs and ensure smooth vertical teleportation configurations (navmesh configuration for VR).
    *   Add advanced clutter (e.g., heavy appliances requiring two hands to carry). Set `XRGrabInteractable` to require **Two-Handed Grab** (attaching secondary grab points).
*   **Task 9.2: Level 3 Design (Large Hoarder Estate)**
    *   Create an extremely cluttered 8-room estate.
    *   Introduce toxic trash hazards (e.g., mold or leaking chemical containers) that require the player to wear a gas mask (filters visual overlay with a circular glass mask shader and muffles background audio for maximum immersion).

#### **Week 10: Multi-Player Co-op Core Network Architecture**
*Networking a high-physics interactive VR game on mobile VR is a major bottleneck. The developer must use a specialized networking solution to synchronize physics and cleaning states without causing severe packet loss and rendering lag.*

```
                 [ Master Client / Host ]
                            │
               (Calculates physics updates)
                            │
                            ▼
        [ State Event: Trash ID 14 Disposed ]
                            │
           ┌────────────────┴────────────────┐
           ▼                                 ▼
   [ Client 1 (Quest) ]              [ Client 2 (Quest) ]
   (Deactivates visual)              (Deactivates visual)
   (Plays local particle FX)         (Plays local particle FX)
```

*   **Task 10.1: Photon Fusion Setup**
    *   Import **Photon Fusion SDK (Shared Mode)**.
    *   Create connection lobby UI inside the Player Hub Office (Join Room, Create Room via simple 4-digit codes).
*   **Task 10.2: VR Player Synchronizer**
    *   Create a `NetworkPlayer` prefab consisting of a synchronized Head and two Hands (represented by simple hand models or stylized avatars).
    *   Use `NetworkTransform` on the Head and Hands to sync movement smoothly over the network. Disable local rendering of own avatar meshes to avoid visual overlapping.
*   **Task 10.3: Cleaning State Network Synchronization**
    *   *Do NOT sync the continuous physics position of hundreds of trash pieces.* This will cause the Quest CPU to bottleneck.
    *   *Optimal Solution:* Keep trash items as local physical objects. When a player grabs a trash item, take network authority.
    *   When the item is thrown into the `TrashBag`, invoke a networked **RPC (Remote Procedure Call)**: `RPC_DisposeTrash(string trashUID)`. All clients will disable the trash object locally and play the disposal visual/audio effects.
    *   Network-sync wall paint progress using an array of floats representing the segments' paint percentages. Sync this array every 500ms (not every frame) to preserve bandwidth.

#### **Week 11: SFX, Ambient Music, & Advanced VR Haptics**
*   **Task 11.1: Dynamic Scrubbing & Vacuuming Audio**
    *   Create a script `ContinuousInteractionAudio.cs` that monitors the velocity of the sponge or paint roller relative to a dirty surface.
    *   Modulate the AudioSource volume and pitch dynamically:
        *   `volume = Mathf.Clamp01(toolVelocity * velocityMultiplier)`
        *   `pitch = Lerp(0.8f, 1.3f, toolVelocity)`
*   **Task 11.2: General SFX Integration**
    *   Integrate realistic spatial 3D audio (using **Oculus Spatializer** or Unity's basic HRTF MS HRTF Spatializer).
    *   Add high-fidelity sounds: trash dropping on floor (metallic clank, paper rustle, wood thud based on material Tag), metal toolbox opening, wall squeegee sounds, satisfying cash register "cha-ching" sound when finishing contracts.
*   **Task 11.3: Advanced Haptics Integration**
    *   Program unique haptic patterns for the Quest controllers via standard OpenXR/Oculus SDK:
        *   *Sponge Scrubbing:* Soft continuous rumble (frequency: 120Hz, amplitude: 0.15f).
        *   *Hammer Strike:* Sharp, heavy, immediate pulse (frequency: 280Hz, amplitude: 1.0f for 0.1s).
        *   *Vacuuming/Power-washing:* Steady constant vibration (frequency: 80Hz, amplitude: 0.3f).

#### **Week 12: Game Modes Integration**
*   **Task 12.1: Single-Player Career Mode System**
    *   Create the linear career loop: Complete Level 1 -> Receive payment -> Unlock Level 2 on Hub laptop -> Complete Level 2 -> Unlock Level 3.
*   **Task 12.2: Timed Challenge Mode System**
    *   Implement countdown timers (e.g., 8 minutes to clean Level 1).
    *   Add a wrist-watch UI that flashes red and beeps when less than 1 minute remains.
    *   Calculate performance ratings: Gold Star (100% clean within 5 mins), Silver Star (clean within 8 mins), Bronze Star (completed after timer). Assign bonus money multipliers based on the final star rating.
*   **Task 12.3: Relax Mode (No Timer)**
    *   Standard mode with no timers and no failing criteria. Complete at player's own leisure.

---

### 🚀 Phase 4: Testing, Final Polish & Delivery (Weeks 13-14)
**Objective:** Perform aggressive optimization to pass Meta Store/App Lab framerate requirements, execute extensive bug sweeps, add comfort options, and package the delivery.

#### **Week 13: Standalone Meta Quest Profiling & Optimization (Crucial VR Phase)**
*Quest hardware is mobile-tier; optimization is the most critical stage. Implement the following parameters:*

*   **Task 13.1: Profile Setup**
    *   Compile a **Development Build** of the APK. Run the game while connected to the **Unity Profiler** and **Oculus OVR Metrics Tool** to monitor real-time CPU/GPU loads and frame-drop statistics.
*   **Task 13.2: Render Pipeline & Draw Call Optimization (Target: < 150 Draw Calls)**
    *   Enable **Static Batching** on all static furniture and architecture.
    *   Enable **GPU Instancing** on duplicate clutter objects (like empty plastic bottles, tin cans, pizza boxes).
    *   Ensure all opaque textures are assigned to a single **Texture Atlas** per room where possible (combining kitchen items, bedroom trash, etc.) to minimize material swaps.
    *   Keep visible geometric triangle count strictly **under 350,000 triangles** at any viewpoint.
*   **Task 13.3: CPU & Physics Optimization**
    *   Configure the **Physics Collision Matrix** in Unity: Disable collisions between trash items themselves (Layer "Trash" should not collide with Layer "Trash") to completely avoid CPU-destroying physics calculations when a pile of garbage is shifted or stirred.
    *   Replace mesh colliders on all debris and furniture with highly performant **Primitive Colliders (Box, Sphere, Capsule)** or simplified Convex colliders (maximum 16 vertices).
*   **Task 13.4: Fixed Foveated Rendering (FFR)**
    *   Using the Oculus/Meta XR plugin script, set Fixed Foveated Rendering to **High** or **Dynamic**. This renders the periphery of the lenses at a lower resolution, boosting GPU performance on Quest 2/3 by 15-25%.

#### **Week 14: Quality Assurance, Comfort Options, & Client Handover**
*   **Task 14.1: VR Comfort Settings Implementation**
    *   Provide a settings UI (on the virtual tablet PC) featuring:
        *   Locomotion Type: Teleportation / Smooth Joystick locomotion.
        *   Turning Type: Snap Turn (30°, 45°, 90°) / Smooth continuous turn.
        *   Comfort Vignette: On / Off (restricts field-of-view during fast movement to prevent motion sickness).
        *   Dominant Hand Configuration: Left-handed / Right-handed belt layout mirroring.
*   **Task 14.2: Comprehensive QA Test Cycles**
    *   Ensure all levels can be fully cleaned to 100%. Verify that dynamic save files accurately record progress, cash balances, and tool upgrades.
    *   Test the multiplayer connection: ensure client joins, grabs objects, synchronizes state, and leaves without breaking the host game state.
*   **Task 14.3: final Deliverables Assembly & Handover**
    *   **Meta Quest Standalone Build:** Produce optimized, release-ready sideloadable `.apk` packages (and companion `.obb` files if size exceeds 4GB) for Quest 2 and Quest 3.
    *   **Unity Project Directory:** Ensure all assets are highly structured:
        ```text
        Assets/
        ├── _Project/
        │   ├── Animations/
        │   ├── Audio/ (SFX & Ambient Music)
        │   ├── Prefabs/ (VR Rig, Trash, Upgrades, Furniture)
        │   ├── Scenes/ (Hub, Level1, Level2, Level3)
        │   ├── Scripts/ (Managers, Player, Interactions, Network)
        │   ├── Shaders/ (URP Clean/Dirty shaders)
        │   └── Textures/ (Optimized Atlases)
        ```
    *   **Documentation:** Deliver a detailed, developer-oriented documentation PDF outlining compilation steps, multi-device networking setups, lightmap-rebaking settings, and custom asset insertion instructions for future expansions.

---

## 💡 Pro Tips & Design Secrets for the Developer

1. **The "Satisfying Sound" Principle:** In realistic cleanup games like *PowerWash Simulator*, visual feedback is only half the reward. The audio sweep of a dirty floor turning clean must be crystal-clear, distinct, and directly proportional to the physical motion of the sponge.
2. **Quest 2 vs. Quest 3 Scaling:**
    *   *Quest 2:* Run with Fixed Foveated Rendering set to **Medium/High**, textures at 1024px, and targets stable **72 FPS**.
    *   *Quest 3:* Utilize the Snapdragon XR2 Gen 2 chip. Enable higher quality shadows, run with FFR set to **Low/Dynamic**, increase resolutions of primary texture maps, and target stable **90 FPS** with improved color depth and anisotropic filtering.
3. **Optimizing Multiplayer Physics Sync:** Standalone Quest processors will stutter if physical items bounce off each other continuously across client systems. When a player lets go of an item, let it settle for 1 second, then **freeze its Rigidbody** (`isKinematic = true`) to disable local physics updates. Reactivate physics only when picked up again. This saves substantial processor cycles.

---
*Prepared by AI Architect for Fiverr Level 1 Developer Jarif Haque*
