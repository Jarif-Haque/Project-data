# HOARDER HERO — Complete Object Setup Manual
**How to set up every object category & system in the Unity Editor.**

All objects go on the **Default layer** (project rule). All gameplay C# uses namespace `HoarderHero.Core`.
Scripts live in `Assets/02_Scripts/<subfolder>/`.

> Tag rules: **Trash** = tag "Trash". **Valuable** = tag "Valuable". **Tools** = tag "Tool". **Repairables** = tag "Hammer" on the hammer only.

---

## 1. CORE SCRIPTS (attach to many objects)
These two go on most interactable items.

| Script | Where | Why |
|---|---|---|
| `ItemProperties.cs` | Any item you interact with | Sets Category, ItemID, CleanupValue, PurchaseCost, RequiresTwoHands. |
| `BaseInteractableItem.cs` | Any grabbable item | Makes it grabbable (XRGrabInteractable) + haptics + drop sounds. Auto-adds Rigidbody + AudioSource. |

**BaseInteractableItem defaults:** Movement Type = Instantaneous (anti-shake), Collision Detection = Continuous.

---

## 2. TRASH (bin it)
**Goal:** item you throw in the TrashBin.

Setup per trash object:
1. Add **Box Collider** (Is Trigger OFF) + **Rigidbody** (Use Gravity ON, Is Kinematic OFF).
2. Add **ItemProperties** → **Category = Trash**, **ItemID** = `soda` / `can` / `box`, etc. **CleanupValue** = how much cash.
3. Add **BaseInteractableItem**.
4. **Tag = "Trash"** (ItemProperties auto-sets it in Start if Category is Trash, but set it manually too).
5. Make it a **prefab** (`PFB_Trash_...`), then drop it into `ItemScatterer` → Trash pool.

**The bin:** object with `TrashDisposalZone.cs` + a **trigger Collider** + **AudioSource**. It vacuums tagged-Trash items in, plays sound, spawns dust, adds cash, and calls `RoomVolume.NotifyItemRemoved()`.

---

## 3. VALUABLE (sell it)
**Goal:** item you don't bin — it pays cash (or belongs in a sell box).

Setup per valuable object:
1. **Box Collider** (OFF) + **Rigidbody** (ON).
2. **ItemProperties** → **Category = Valuable**, **ItemID** = `watch` / `coin`, **CleanupValue** = high cash (e.g. 50).
3. **BaseInteractableItem**.
4. **Tag = "Valuable"**.
5. Make prefab `PFB_Val_...` → drop into `ItemScatterer` → Valuable pool.

*(Optional sell box: a trigger that reads Valuable tag and gives cash + destroys.)*

---

## 4. CLUTTER (hoarder mess — acts as Trash)
**Goal:** cardboard boxes / junk that makes rooms feel real. It behaves exactly like Trash (you bin it).

Setup per clutter object:
1. **Box Collider** (OFF) + **Rigidbody** (ON).
2. **ItemProperties** → **Category = Trash** (so it bins like trash), **ItemID** = `cardboard` / `paper`.
3. **BaseInteractableItem**.
4. **Tag = "Trash"**.
5. Make prefab `PFB_Clutter_...` → drop into `ItemScatterer` → Clutter pool.

> Difference from Trash: purely visual variety. Functionally identical to Trash.

---

## 5. ORGANIZE (sort onto a shelf)
**Goal:** item placed onto a target slot (book, trophy, shoe).

Setup per organize object:
1. **Box Collider** (OFF) + **Rigidbody** (ON).
2. **ItemProperties** → **Category = Organize**, **ItemID** = `book` / `trophy`.
3. **BaseInteractableItem**.
4. Make prefab `PFB_Org_...` → drop into `ItemScatterer` → Organize pool.

**The shelf slot** (the target):
1. Empty object on the shelf → **Box Collider** (Is Trigger ON, sized to item).
2. Add **`OrganizeTargetZone.cs`**.
3. Inspector: **Target Item Prefab** = your organize prefab. **Snap Pivot** = child empty marking exact position/rotation. **Ghost Material** = transparent hologram mat.
4. Wire **On Item Successfully Organized** → add cash / progress.

When the player holds the item near the slot, a green ghost appears; release → it snaps, freezes, disables grabbing.

---

## 6. STAIN / DIRT (scrub it with the sponge)
**Goal:** surface grime on walls/floor/roof cleaned by the Sponge.

Setup per stain prefab:
1. Your stain is a **3D object** (or 2D sprite) with a **collider** (BoxCollider or BoxCollider2D).
2. Add **`DirtyTargetObject.cs`** (this is what makes the sponge clean it). Set **Cash Reward**, **Progress Increment**, **Clean Sound**, **Dissolve Particle**.
3. Make it a prefab `PFB_Stain`.

**Scatter them:** on each Room, `StainPlacer.cs` → **Stain Prefab** slot = your stain prefab. Options: **Stain Count**, **Min/Max Size**, **Resize Stains To Fit**, **Wall Surface Offset** (raise to 0.15–0.2 if stains sink into walls).

Cleaning it → `DirtyTargetObject.DissolveAndClean()` → cash + `RoomVolume.NotifyItemRemoved()`.

---

## 7. WALLS & FLOOR (paint + polish)
**Walls that paint:**
1. Build wall as cube(s). Base mesh needs vertices (a subdivided plane works best for paint lerp; a cube works for color swap).
2. Add **`WallPaintSegment.cs`** + **Collider (Is Trigger ON)** + **AudioSource**.
3. Wire **On Segment Fully Painted** → cash/progress.
4. Paint with `PaintRoller` dipped in `PaintBucket` (color lerp).

**Paint bucket:** cylinder + child "liquid" renderer + **`PaintBucket.cs`** (color) + trigger collider.
**Paint roller:** tool prefab + **`PaintRoller.cs`** + renderer of the roller cylinder.

**Floor polish (3.3 later):** keep floor with a "dirty" material; on `RoomVolume.onRoomCleaned`, swap to a polished material.

---

## 8. REPAIRABLE (hammer it)
**Goal:** broken furniture fixed with the hammer.

Setup the object (e.g. `Repairable_Desk_System`):
1. Parent empty object. Two child groups: **Broken_State** (visible at start) + **Repaired_State** (hidden at start).
2. Parent gets **Collider (Is Trigger ON)** + **AudioSource**.
3. Add **`RepairableObject.cs`**:
   - **Broken Mesh Group** = Broken_State
   - **Repaired Mesh Group** = Repaired_State
   - **Hits Required** = 3, **Minimum Strike Speed** = 0.8
   - **Hit Sound / Success Sound** + particles.
4. Wire **On Object Fully Repaired** → cash/progress.

**The hammer:** tool prefab + **`RepairTool.cs`** + **`BaseInteractableItem`** + **Tag = "Hammer"**.
> The hammer runs its own trigger scan and calls `RepairableObject.RegisterStrikeFromTool(...)` — this is what makes held swings work (kinematic fix).

---

## 9. TOOLS (belt + function)
All tools: **`BaseInteractableItem`** + **Tag = "Tool"** so the belt accepts them, plus their function script.
- **Sponge** → `SpongeRayCleaner.cs` (point laser / scrub) + `ItemProperties` (Category Organize).
- **Hammer** → `RepairTool.cs`.
- **Paint Roller** → `PaintRoller.cs`.
- **Paint Bucket** → `PaintBucket.cs` (this one is an Environment object, not a belt tool — give Tag "Tool" only if you want it on the belt).
- **Decorator Tablet** → `DecoratorTabletController.cs` (browse + place furniture).
- **Bug Spray** → (Phase 3.7, not built yet).

**Belt:** `InventoryBeltSync.cs` (follows camera + only keeps `Tool`-tagged items). Sockets = `XRSocketInteractor` children.

---

## 10. FURNITURE / DECORATION (tablet shop)
Data (ScriptableObjects):
1. Right-click → **Create → HoarderHero → Furniture Item** → name `SO_Item_Sofa`.
   - Set **itemID**, **displayName**, **category**, **price**, **solidPrefab** (the physical furniture prefab), optional **customGhostPrefab**.
2. Create **Create → HoarderHero → Furniture Catalog Database** → `SO_FurnitureCatalog` → add your SO items to **Available Items**.

The tablet:
1. Tablet object + **`DecoratorTabletController.cs`** (it's a BaseInteractableItem).
2. Assign **Catalog Database** = `SO_FurnitureCatalog`, UI texts, materials.
3. Controller nav: **Y/X (left)** next/previous, **B/A (right)** next/previous (auto via `InputDevices`).
4. Index trigger places the item (deducts cash from `VRMenuTablet`).

---

## 11. ROOMS & LEVEL (2.6)
Each room (Kitchen / LivingRoom / Bedroom / Bathroom):
1. Empty object under `Level1_House` → **BoxCollider (Is Trigger ON)** sized to the room.
2. Add **`RoomVolume.cs`** → **Room Name** = e.g. "Kitchen". Wire **onRoomCleaned** → (later) polish floor / repair box / design phase.
3. Add **`ItemScatterer.cs`** → assign Trash/Clutter/Valuable/Organize prefab pools + counts.
4. Add **`StainPlacer.cs`** → assign stain prefab + counts.

`ItemScatterer` + `StainPlacer` call `RoomVolume.AddMess(...)` automatically. Cleaning calls `NotifyItemRemoved()` → when 0, fires `onRoomCleaned` + `ProgressionManager.MarkRoomCleaned(roomName)`.

---

## 12. PROGRESSION / SAVE / SHOP (2.7)
1. **`ProgressionManager.cs`** → on a `ProgressionManager` GameObject (DontDestroyOnLoad). Set Starting Cash + Available Upgrades.
2. **`SaveSystem.cs`** → static helper, auto-used by ProgressionManager. Save path: `Application.persistentDataPath/profile.json`.
3. **`UpgradeStation.cs`** → the office laptop shop. Grab laptop → index trigger → `ToggleShop()` → world-space canvas with one button per upgrade.
4. **`VRMenuTablet.cs`** → the wrist watch; shows cash + progress; `SetCash()` used on load.

---

## Quick Reference — Which script goes on what
| Object | Scripts | Tag |
|---|---|---|
| Trash | ItemProperties(Trash) + BaseInteractableItem | Trash |
| Valuable | ItemProperties(Valuable) + BaseInteractableItem | Valuable |
| Clutter | ItemProperties(Trash) + BaseInteractableItem | Trash |
| Organize item | ItemProperties(Organize) + BaseInteractableItem | — |
| Organize shelf | OrganizeTargetZone | — |
| Stain | DirtyTargetObject | — |
| Wall (paint) | WallPaintSegment | — |
| Paint bucket | PaintBucket | (Tool if on belt) |
| Paint roller | PaintRoller + BaseInteractableItem | Tool |
| Repairable | RepairableObject | — |
| Hammer | RepairTool + BaseInteractableItem | Hammer |
| Sponge | SpongeRayCleaner + BaseInteractableItem | Tool |
| Decorator tablet | DecoratorTabletController | Tool |
| Room | RoomVolume + ItemScatterer + StainPlacer | — |
| Trash bin | TrashDisposalZone | — |
| Belt | InventoryBeltSync (+ XRSocketInteractor children) | — |
