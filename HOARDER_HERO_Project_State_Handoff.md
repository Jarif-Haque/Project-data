# HOARDER HERO — Project State & Continuation Handoff Document

> **Purpose:** This is a complete snapshot of the HOARDER HERO project so a NEW AI assistant can pick up exactly where we left off, fix any error, and finish the game. If something breaks, paste this whole file to the next AI along with the error text.
>
> **Last updated:** 2026-07-15 (Asia/Dhaka). Developer: Jarif Haque (Fiverr L1). Client: toiahgordon.

---

## 0. How to use this document (for the next AI)
1. Read **Section 1–3** for project context.
2. **Section 4** = exact current state of every script + task (done / in-progress / pending).
3. **Section 5** = the ordered plan to finish the game.
4. **Section 6** = critical Unity 6 / XRI 3.0 facts (do NOT re-discover these — they caused many errors).
5. **Section 7** = known bugs already fixed + troubleshooting (so you don't repeat them).
6. Scripts live in `/home/user/Unity6_Scripts/` (the user copies them into `Assets/02_Scripts/<subfolder>/` inside the Unity project).

---

## 1. Project Overview
- **Game:** HOARDER HERO — realistic VR home-restoration / cleanup game.
- **Engine:** Unity **6000.4.11f1** (Unity 6 LTS), URP (Universal Render Pipeline).
- **Target:** Meta **Quest 2 & Quest 3** standalone VR (Android build).
- **XR package:** XR Interaction Toolkit **3.4.1** (XRI 3.x). OpenXR + Oculus Touch profile.
- **Budget / timeline:** $500, 14-week timeline, 4 phases.
- **Project name:** `HOARDER_HERO`. Active scene: `01_Bedroom_Prototype`.
- **Client dashboard:** `https://jarif-haque.github.io/Hoarder-Hero-Report/` (GitHub repo `Hoarder-Hero-Report`). Login passkey: **`hoarder777`**. The dashboard auto-syncs from `progress.json` (committed via GitHub API by the Developer Portal).
- **Hard project rules:**
  - **Everything on the Default layer.** No custom physics layers (the user explicitly rejected them). *Exception:* the belt tool-filter uses Unity **Tags** (not layers) — see Section 7.
  - Gameplay logic goes on the relevant objects when requested.
  - Scripts must include code-generated fallback FX/particles when no asset is assigned.
  - All gameplay C# uses namespace **`HoarderHero.Core`**.

---

## 2. File / Folder Architecture (Unity project)
Root folder `_HoarderHero` (leading underscore so it sorts first) with 10 numbered subfolders:
`01_Scenes`, `02_Scripts` (subfolders: Cleaning, Core, Decorating, Interactions, Painting, Player, Repairing), `03_Prefabs`, `04_ScriptableObjects`, `05_Materials`, `06_Shaders`, `07_Models`, `08_Textures`, `09_Audio`, `10_VFX`.
Naming prefixes: `PFB_` (prefab), `MAT_` (material), `TEX_` (texture), `SO_` (scriptable object), `SFX_`/`BGM_` (audio).
Scripts are copied from `/home/user/Unity6_Scripts/` into `Assets/02_Scripts/<subfolder>/`.

---

## 3. Scene Structure — `01_Bedroom_Prototype`
Current Hierarchy (confirmed):
- `Directional Light`
- `XR Origin (XR Rig)` — *Tracking Origin Mode = Floor*, *Camera Offset Y = 1.36*. Contains Main Camera (with Tracked Pose Driver) + Left/Right controllers.
- `EventSystem`
- `Level1_House` (empty GameObject) → Floor (Plane), Walls (8 cubes: N/S/E/W outer + 4 inner divider segments with doorways), optional ceiling (skipped for now).
  - 4 room children, each with a **BoxCollider (Is Trigger)** + **RoomVolume** + **ItemScatterer** + **StainPlacer** + (recommended) a **Light Probe Group**:
    - `Kitchen` (center -2.5,1.5,-2.5, size 5,3,5)
    - `LivingRoom` (center 2.5,1.5,-2.5, size 5,3,5)
    - `Bedroom` (center -2.5,1.5,2.5, size 5,3,5)
    - `Bathroom` (center 2.5,1.5,2.5, size 5,3,5)
- Tools / interactables: `Sponge`, `Hammer`, `Paint_Roller`, `Paint can Red`, `Decorator_Tablet`, `Trash bin 1`, `Repairable_Desk_System`, `Stanes`.

---

## 4. Script Inventory & Status

> Legend: ✅ written & compile-clean · 🟡 written, needs headset play-test confirmation · 🔲 pending/not started

| Script | System | Status | Notes |
|---|---|---|---|
| `BaseInteractableItem.cs` | Core | ✅ | Base class for grabbables; `SendHapticRumble()`; sets `movementType = Instantaneous` in Awake; `OnDestroy` overridable. |
| `ItemProperties.cs` | Core | ✅ | Fields: `ItemID` (string), `Category` (enum Trash/Valuable/Organize/Repair), `CleanupValue`, `PurchaseCost`, `RequiresTwoHands`. |
| `VRMenuTablet.cs` | Core/UI | ✅ | Singleton `VRMenuTablet.Instance`; methods `AddCash(float)`, `UpdateProgress(float)`, `SetActiveTaskInstruction(string)`; has `public float CurrentCash` and `public float GetCurrentCash()` (added to fix a prior VS Code error). |
| `VRFPSCounter.cs` | Core | ✅ | FPS overlay. |
| `TrashDisposalZone.cs` | 1.3 Trash | ✅ | Trash bin processing. |
| `InventoryBeltSync.cs` | 1.5 Belt | ✅ (just fixed) | Follows camera; **now also filters belt sockets** so only `Tool`-tagged items snap in (see Section 7). |
| `SpongeRayCleaner.cs` | 2.2 Cleaning | ✅ | Point-and-click + physical sponge wipe; dual `Physics.Raycast` + `Physics2D.GetRayIntersection` for 2D dirt. |
| `DirtyTargetObject.cs` | 2.2 Cleaning | ✅ | The "stain" target the sponge cleans. **Your stain prefab MUST have this script + a collider.** |
| `ScrubInteractable.cs` | 2.2 Cleaning | ✅ | Scrub interaction. |
| `URP_DirtVertexScrub.shader` | 2.2 Cleaning | ✅ | Vertex scrub shader. |
| `RepairTool.cs` | 2.3 Repair | ✅ | Hammer tool. |
| `RepairableObject.cs` | 2.3 Repair | ✅ | Broken furniture fixed by hammer. |
| `PaintBucket.cs` | 2.4 Painting | ✅ | Paint source. |
| `PaintRoller.cs` | 2.4 Painting | ✅ | Roller absorbs/applies color. |
| `WallPaintSegment.cs` | 2.4 Painting | ✅ | Wall panel color lerp. |
| `FurnitureItem.cs` | 2.5 Furnish | ✅ | ScriptableObject (`CreateAssetMenu "HoarderHero/Furniture Item"`): itemID, displayName, category, price, solidPrefab, customGhostPrefab, centerOffset, boundsExtents. |
| `FurnitureCatalogSO.cs` | 2.5 Furnish | ✅ | ScriptableObject catalog DB; `GetItemAt` / `GetItemByID`. |
| `DecoratorTabletController.cs` | 2.5 Furnish | 🟡 | Hologram placement + purchase; **controller nav added (Y/X left, B/A right)** — compiles, not yet headset-confirmed. |
| `OrganizeTargetZone.cs` | 2.1 Organize | ✅ | Sort-to-shelf zone. |
| `RoomVolume.cs` | 2.6 Level | ✅ | Defines a room; `AddMess(int)`, `NotifyItemRemoved()`, `IsClean`, fires `onRoomCleaned` UnityEvent. |
| `ItemScatterer.cs` | 2.6 Level | 🟡 | Scatters Trash/Clutter/Valuable/Organize into a room. **Never resizes prefabs**; empty pool = skipped (no placeholder cubes). |
| `StainPlacer.cs` | 2.6 Level | 🟡 | Scatters stains on floor/walls/ceiling using `roomBox.bounds`; sizing toggle; `Wall Surface Offset` keeps them proud of walls. |
| `BeltTool.cs` | (deprecated) | ❌ DO NOT USE | Created earlier; user told to DELETE. Belt filter is in `InventoryBeltSync.cs` instead. |
| `ToolSocket.cs` | (deprecated) | ❌ DO NOT USE | Created earlier; user told to DELETE. Not needed. |

**Previously reported but UNCONFIRMED bugs:**
- *Stuck camera at floor in headset after XRI re-import.* Advised fix: re-assign `XRI Default Input Actions` on XR Origin's **Input Action Manager** (Action Assets Size=1, Element 0) and on Main Camera's **Tracked Pose Driver** (Tracking Type = Rotation And Position; Position = `centerEyePosition [XRHMD]`; Rotation = `centerEyeRotation [XRHMD]`; Reset if broken). **Verify in headset.**
- Pink/magenta screen (URP asset disconnected) — resolved by re-assigning URP asset in Project Settings → Graphics.
- Duplicate assembly error (duplicate `Outhers/Samples/...` folder) — resolved by deleting the duplicate; keep `Assets/Samples/XR Interaction Toolkit/3.4.1/`.

---

## 5. Task / Phase Status (mirrors `progress.json`)
- **Phase 1 (Core, 1.1–1.6):** ✅ COMPLETE.
- **Phase 2:**
  - 2.1 Item Organization — ✅
  - 2.2 Wall Cleaning & Sponge — ✅
  - 2.3 Structural Repair (Hammer) — ✅
  - 2.4 Wall Painting — ✅
  - 2.5 Furnishing & Decoration Catalogs — ✅ (active → mark complete)
  - **2.6 Interactive Level 1 Construction — 🟡 ACTIVE / nearly done** (house geometry, 4 rooms, ItemScatterer, StainPlacer, lighting, belt filter all coded; needs final play-test + mark complete).
  - 2.7 Progression, Save System & Shop — 🔲 PENDING (next).
- **Phase 3 (Client Feedback — inserted after 2.x as 3.1–3.11; old expansion tasks shifted to 3.12–3.18):**
  - 3.1 Soap Bubble Cleaning Particles — 🔲
  - 3.2 Fully Cleanable & Wallpapered Walls — 🔲
  - 3.3 Polished Floor State — 🔲
  - 3.4 Larger Trash & Cardboard Clutter — 🔲
  - 3.5 Finished-Room Showcase — 🔲
  - 3.6 Scurrying Rats — 🔲
  - 3.7 Scatter Bugs & Bug Spray Tool — 🔲
  - 3.8 Toolbelt (Sponge/Hammer/Bug Spray) + Repair Box — 🔲
  - 3.9 Furniture Customization After Repair — 🔲
  - 3.10 Room Design Phase (3 Style Options) — 🔲
  - 3.11 FIX: Trash Bag Stuck on Player Head — 🔲
  - 3.12 Level 2 Assembly — 🔲
  - 3.13 Level 3 Assembly — 🔲
  - 3.14 Multiplayer Co-Op Core — 🔲
  - 3.15 Co-Op Progress Sync — 🔲
  - 3.16 Sound Effects & Music — 🔲
  - 3.17 VR Haptic Vibrations — 🔲
  - 3.18 Contract Challenges Mode — 🔲
- **Phase 4 (Polish/Delivery, 4.1–4.5):** 🔲 PENDING (Perf profiles, physics optimization, QA, comfort config, final .apk build).

---

## 6. Critical Unity 6 / XRI 3.0 Technical Facts (do NOT re-discover)
These caused the majority of errors. Honor them:
- **XRI 3.0 deprecations:** `XRBaseControllerInteractor` → **`XRBaseInputInteractor`**; `ActionBasedController` → deprecated; `XRBaseInteractable` now in namespace `UnityEngine.XR.Interaction.Toolkit.Interactables`; Interactors in `...Toolkit.Interactors`.
- **Event arg name:** `SelectExitedEventArgs` is WRONG → correct is **`SelectExitEventArgs`** (and `SelectEnterEventArgs` for enter).
- **Rigidbody velocity** → use **`linearVelocity`**, not `velocity`.
- **Trigger / index trigger:** `grabInteractable.activated.AddListener(OnMethod)` with `ActivateEventArgs` is the golden compile-safe way.
- **Haptics:** `interactor is XRBaseInputInteractor inputInteractor` → `inputInteractor.xrController?.SendHapticImpulse(amp, dur)`.
- **Kinematic collision trap:** Held tools use `MovementType.Instantaneous` → kinematic Rigidbody → no reliable `OnCollisionEnter`/`OnTriggerEnter`. FIX: the MOVING tool runs its own `OnTriggerEnter` and calls a public method on the target.
- **Kinematic velocity = 0 bug:** track speed manually: `distanceMoved = Vector3.Distance(current, last); speed = distanceMoved / Time.deltaTime;`
- **Self-collision raycast:** filter self-hits via `hit.collider.transform.IsChildOf(transform)` or disable own colliders.
- **LineRenderer invisible:** assign `new Material(Shader.Find("Hidden/Internal-Colored"))`.
- **2D dirt objects (Box Collider 2D):** use BOTH `Physics.Raycast` AND `Physics2D.GetRayIntersection`.
- **ParticleSystem colorOverLifetime:** use `new ParticleSystem.MinMaxGradient(gradient)`, NOT `MinMaxCurve`.
- **ShaderLab error:** `[Header("text")]` with quotes breaks the parser — remove the quotes.
- **Controller face buttons (compile-safe, version-independent):** do NOT use `interactorsSelecting` / `XRBaseInputInteractor` / `xrController.inputDevice` / `CommonUsages` (these error in this build). Instead poll both controllers directly:
  ```csharp
  InputDevice leftHand = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
  leftHand.IsPressed(InputHelpers.Button.PrimaryButton, out bool xNow);   // X
  leftHand.IsPressed(InputHelpers.Button.SecondaryButton, out bool yNow); // Y
  // Right hand: InputDevices.GetDeviceAtXRNode(XRNode.RightHand); A = PrimaryButton, B = SecondaryButton
  ```
  (Mapping: Left = Y next / X previous; Right = B next / A previous. Gated by `isSelected`.)
- **Belt socket eject (this build):** `XRInteractionManager` has NEITHER `Deselect` NOR `CancelInteractableSelection`. To eject an item from a socket, use the socket's **`EndManualInteraction()`** (see Section 7).

---

## 7. Known Issues, Bugs Fixed & Troubleshooting
**Belt grabbed everything (trash/clutter snapped in):**
- Cause: belt uses default `XRSocketInteractor` children that accept any grabbable.
- Fix (in `InventoryBeltSync.cs`, NO new script): on `Awake` find child `XRSocketInteractor`s, subscribe to `selectEntered`; in handler, if item is NOT tagged `Tool`, call `socket.EndManualInteraction()` to eject. User must tag tools (Sponge/Hammer/PaintRoller/PaintBucket/Tablet) with a Unity Tag named **`Tool`**.

**Stains sunk into walls / items looked stretched:**
- Stretch cause: scattered items were **parented** to a non-uniformly-scaled room/house → shear. Fix: items/stains now spawn at scene root (no `SetParent`), and `ItemScatterer` explicitly copies `prefab.transform.localScale`.
- Stain-in-wall cause: placed only 0.02 m proud while walls are thicker. Fix: `StainPlacer` uses `roomBox.bounds` (true world bounds, robust to collider offset) + a tunable `Wall Surface Offset` (default 0.1) so stains sit proud of the wall. If stains still sink, raise `Wall Surface Offset` to 0.15–0.2.
- Floor stains use `floorYOffset = 0.02` (proud above floor) — user confirmed floor is perfect.

**Controller next/previous buttons (DecoratorTabletController):**
- Implemented Y/X (left) and B/A (right) via `InputDevices.GetDeviceAtXRNode` + `InputHelpers.Button` (see Section 6). Replaces the broken `interactorsSelecting`/`xrController` approach.

**Compile errors already resolved this session (so you don't repeat):**
- `interactorsSelecting` / `XRBaseInputInteractor` / `xrController.inputDevice` / `controllerNode` → replaced with `InputDevices.GetDeviceAtXRNode` + `InputHelpers.Button`.
- `IsPressed(CommonUsages.primaryButton, ...)` → error "cannot convert InputFeatureUsage<bool> to InputHelpers.Button" → use `InputHelpers.Button.PrimaryButton` / `.SecondaryButton`.
- `interactable.interactionManager?.Deselect(...)` / `CancelInteractableSelection(...)` → "XRInteractionManager does not contain Deselect" → use `socket.EndManualInteraction()`.

**General troubleshooting:** If a red compile error appears, **paste the exact error text** (this environment cannot see screenshots). Match the error line to the script; 90% of errors are XRI 3.0 API naming (Section 6).

---

## 8. Plan to Finish the Game (remaining work, in order)
1. **Finish & confirm 2.6** (ACTIVE). Verify: 4-room house built, ~100+ items scattered via `ItemScatterer` (assign real prefabs to pools), stains via `StainPlacer`, GPU Progressive light bake + Light Probe Group, belt only holds `Tool`-tagged items. Mark 2.6 complete → set 2.7 active.
2. **2.7 Progression / Save / Shop** (PENDING). `ProgressionManager.cs` + `SaveSystem.cs`: JSON save to `Application.persistentDataPath/profile.json`; cash rewards; office-hub laptop upgrade shop. Hook `RoomVolume.NotifyItemRemoved()` from `TrashDisposalZone` (trash) and `DirtyTargetObject` (stain cleaned) so room-clean detection + 3.x gating works.
3. **Phase 3 Client Feedback (3.1–3.11)** (PENDING). Do in this order (some need 2.6 rooms first):
   - 3.1 Soap bubble particles on sponge scrub (add ParticleSystem child to Sponge).
   - 3.11 **FIX trash-bag-on-head bug** (de-parent the large trash bag from the player rig / spawn at world, not on camera).
   - 3.3 Polished floor when room clean (swap floor material on `RoomVolume.onRoomCleaned`).
   - 3.2 Fully cleanable/wallpapered walls (grime layer removable by sponge).
   - 3.4 Larger trash + cardboard clutter (expand `ItemScatterer` counts / new prefabs).
   - 3.5 Finished-room showcase (decorated variant shown after clean).
   - 3.6 Scurrying rats (ambient during cleaning).
   - 3.7 Bugs scatter on trash removal + **Bug Spray** tool (new tool, kill bugs on contact).
   - 3.8 Toolbelt includes Bug Spray + "Repair Box" appears after room clean.
   - 3.9 Furniture customization after hammer repair (blankets/pillows, sofa/chairs/table, dining set — ScriptableObject skin swap).
   - 3.10 Room design phase: 3 style options (wall color/wallpaper, flooring, furniture finishes).
4. **Phase 3 Expansion (3.12–3.18)** (PENDING): Level 2 (2-story), Level 3 (estate), Multiplayer co-op core, Co-op sync, Sound/Music, Haptics, Contract challenges.
5. **Phase 4 (4.1–4.5)** (PENDING): Quest perf profiles, physics/collision optimization, QA/bug sweep, comfort config (left-handed, vignette, smooth turn), final `.apk` build & delivery.

**Definition of "game finished":** all 4 phases complete, Level 1 fully playable end-to-end (clean → repair → paint → furnish → customize → save), client feedback items 3.1–3.11 done, built & running on Quest 2/3.

---

## 9. Client / Dashboard Reporting
- After completing a task, update `progress.json` (canonical, GitHub-synced) AND the client HTML dashboards (passkey **`hoarder777`**): mark the task `completed`, set the next as `active`.
- `progress.json` currently has Phases 1–4 with tasks up to 4.5 (25+ tasks; Phase 3 client-feedback inserted as 3.1–3.11, old expansion shifted to 3.12–3.18).
- Other deliverable docs already in `/home/user/`: `HOARDER_HERO_Technical_Developer_Roadmap.md` (+`.docx`), `HOARDER_HERO_Client_Dashboard_Clean.html`, `HOARDER_HERO_Client_Progress_Dashboard.html`, `HOARDER_HERO_Interactive_Dashboard.html`, `HOARDER_HERO_Unity_File_Management_Guide.md`.

---

## 10. Open Items for the Next AI to Confirm
- Is 2.6 actually play-tested & bug-free in the Quest headset? (User was fixing issues up to the belt filter; has not yet said "2.6 done".)
- Was the stuck-camera-in-headset bug resolved by the Input Action Manager / Tracked Pose Driver re-assignment? (Unconfirmed.)
- Confirm `DecoratorTabletController` controller navigation works in headset.
- Confirm `BeltTool.cs` / `ToolSocket.cs` were deleted from the user's project (they are deprecated/unused).
- The `RoomVolume` clean-gating needs `TrashDisposalZone` and `DirtyTargetObject` to call `NotifyItemRemoved()` (wiring not yet done) — required before 3.3/3.8/3.10.

---

*End of handoff document. Paste this + any new error text to continue.*
