# HOARDER HERO — Task 2.7 FINISH GUIDE
**Progression, Save System & Interactive Shop**

This is the complete, correct setup for Task 2.7. Follow it top-to-bottom.

---

## ✅ What Task 2.7 gives you
1. **Save system** — your cash, cleaned rooms, owned upgrades, and lifetime items cleaned are saved to `Application.persistentDataPath/profile.json` and reloaded every time you start the game.
2. **Progression** — cleaning trash, scrubbing stains, repairing furniture, and selling valuables all add cash to your wrist tablet AND the save file.
3. **Interactive shop** — a laptop you grab and activate (index trigger) that opens a menu to buy upgrades with your cash.

---

## 🔁 The complete loop (how it all connects)
```
CLEAN/SELL  →  cash added via ProgressionManager  →  tablet shows it  →  saved to profile.json
SHOP BUY    →  cash removed via ProgressionManager  →  tablet shows it  →  saved to profile.json
ROOM CLEAN  →  ProgressionManager.MarkRoomCleaned  →  progress% up   →  saved
RESTART     →  ProgressionManager.Load  →  tablet shows saved cash + progress
```

---

## 📁 1. Scripts you need (all in Assets/02_Scripts/Core/)

| Script | Purpose |
|---|---|
| `SaveSystem.cs` | JSON save/load helper (profile.json) |
| `ProgressionManager.cs` | Cash + rooms + upgrades authority, saves/loads |
| `UpgradeStation.cs` | Laptop shop UI + buy logic |
| `VRMenuTablet.cs` | Wrist watch display (cash, %, task) |
| `RoomVolume.cs` | Room tracking + `FindContaining()` + clean event |
| `DirtyTargetObject.cs` | Stain cleaning (now saves cash + finds room) |
| `RepairableObject.cs` | Repair completion (now saves cash) |
| `TrashDisposalZone.cs` | Trash bin (now counts items cleaned) |
| `ItemScatterer.cs` | Spawns trash/clutter/valuable/organize |
| `ItemProperties.cs` | Item category/ID/value + safe tagging |
| `OrganizeTargetZone.cs` | Shelf snapping (ghost on grab) |
| `DecoratorTabletController.cs` | Furniture shop (purchases now save) |
| `SellableValuable.cs` | **Seller tool** (grab valuable + trigger to sell) — recommended |
| `SellerGunTool.cs` | **Seller scanner gun** (aim + trigger + hover price UI) — alternative |

> Use **either** `SellableValuable` (grab+trigger) **or** `SellerGunTool` (aim gun), not both — pick the one you like. Delete the one you don't use.

---

## 🎮 2. Setup the ProgressionManager (MUST be in every scene)

**A. Create a tag** (once per project):
1. `Edit → Project Settings → Tags and Layers → Tags → +`
2. Name: `Tool` (for tools) → Save
3. Name: `Valuable` → Save
4. Name: `Trash` (already exists by default) 

**B. Create the manager object:**
1. In your scene, `Create Empty` → name it **`ProgressionManager`**.
2. Add component **`ProgressionManager`**.
3. Set:
   - **Starting Cash** = `150`
   - **Available Upgrades** = add 3-4 rows:
     - `power_sponge` / "Power Sponge" / cost `100` / desc "Cleans stains 2x faster"
     - `big_bag` / "Big Trash Bag" / cost `150` / desc "Throw 3 items at once"
     - `fast_hammer` / "Fast Hammer" / cost `200` / desc "Repairs furniture faster"
     - `coin_magnet` / "Coin Magnet" / cost `250` / desc "Valuables worth +20%"
4. Leave it in the scene (it auto-persists across levels via DontDestroyOnLoad).

> ⚠️ Only ONE `ProgressionManager` may exist. If you put it in multiple scenes that load together, the second one destroys itself (handled in Awake).

---

## 💾 3. Confirm the save works
- `SaveSystem.cs` writes to `Application.persistentDataPath/profile.json` automatically.
- On Quest this is inside your app's sandboxed storage (`Internal Shared Storage/Android/data/com.yourapp/files/profile.json` on dev builds).
- To reset progress during testing, add a temporary call `SaveSystem.Delete()` or delete the file.

---

## 🛒 4. Build the Upgrade Shop (laptop)

**A. Create the laptop object:**
1. Add a simple laptop-shaped object (or any object) → name it **`UpgradeLaptop`**.
2. Add **`Rigidbody`** (kinematic OFF) + **`Box Collider`**.
3. Add **`BaseInteractableItem`** (so it's grabbable) — tag it `Tool`.
4. Add **`UpgradeStation`**.

**B. Build the world-space shop canvas:**
1. `Create → UI → Canvas` → rename **`ShopCanvas`** → set **Render Mode = World Space**, Scale `(0.002, 0.002, 0.002)`.
2. Deactivate it (`ShopCanvas` off) so it only shows when opened.
3. Drag `ShopCanvas` into **UpgradeStation → Shop Canvas**.
4. Under it, create a **Panel** (child) as the background.
5. Create a child **`ButtonContainer`** (Empty) under the panel → add **Vertical Layout Group** (Child Force Expand = true) → assign into **UpgradeStation → Button Container**.
6. Create a **`StatusText`** (TextMeshPro child) → assign into **UpgradeStation → Status Text**.

**C. Build the upgrade button prefab:**
1. `Create → UI → Button` → name **`UpgradeButton_Prefab`** → drag into Project → make it a prefab.
2. Its child `Text (TMP)` label is auto-filled by the script with name + cost.
3. Assign `UpgradeButton_Prefab` into **UpgradeStation → Upgrade Button Prefab**.

**D. Wire the laptop trigger:**
1. Select `UpgradeLaptop` → find `BaseInteractableItem` → **Activated** event (the `+`).
2. Drag `UpgradeLaptop` into the object slot → select **UpgradeStation → ToggleShop**.

**E. VR button clicking needs an XR UI Input Module:**
- Ensure your **EventSystem** has an **XR UI Input Module** (not the default Standalone Input Module) so controllers can click the buttons in VR.

---

## 📡 5. Setup the Seller tool (pick ONE)

### Option A — SellableValuable (grab + trigger)
Add `SellableValuable` to each valuable prefab. Grab the valuable → press index trigger → it sells.

### Option B — SellerGunTool (aim + trigger + hover price)
1. Make a tool-shaped object → `BaseInteractableItem` + tag `Tool`.
2. Add `SellerGunTool`. Set **Ray Origin** (tip child), **Sell Sound**, price label.
3. Aim at a valuable → green laser + floating `$price` label → trigger to sell.

**Valuables must have:**
- `ItemProperties` → Category = **Valuable**, **CleanupValue** = its worth (e.g. `50`), tag `Valuable`.
- A **collider** so the laser/trigger can hit them.

---

## 🧪 6. Test everything (play mode)

1. **Spawn/enter** → wrist tablet shows `$150.00` (from Starting Cash).
2. **Scrub a stain / bin trash / repair furniture / sell a valuable** → tablet cash rises.
3. **Clean all of one room** → progress% jumps 25%, tablet says "Kitchen cleaned!".
4. **Grab laptop → trigger** → shop opens in front of you with all upgrades.
5. **Buy an upgrade** → cash drops, button stays, "Purchased!" shown.
6. **Exit and re-enter play mode** → cash, progress, and owned upgrades are **loaded from the save file**.

---

## 🐛 Common problems & fixes
| Problem | Cause / Fix |
|---|---|
| Cash resets on restart | `ProgressionManager` missing from scene, or no save file written. Make sure it exists + is active. |
| Progress stuck at 0% | Stains/trash not notifying the room. Ensure room `BoxCollider` trigger covers the room and is on the same area. |
| Clutter can't be binned | Fixed: clutter now spawns tagged `Trash` (ItemScatterer). Make sure your clutter prefabs are in the Clutter pool. |
| Shop doesn't open | Activated event not wired to `ToggleShop`, or laptop not grabbable. Check BaseInteractableItem + event. |
| Buttons don't click in VR | EventSystem needs **XR UI Input Module**. |
| `Tool` tag errors | Create the `Tool` tag in Tag Manager. |

---

## ✅ Task 2.7 DONE when:
- [ ] Save file is created and cash/progress persists across restarts
- [ ] Cleaning/selling adds cash (tablet + save)
- [ ] Buying upgrades deducts cash and saves
- [ ] Room-clean progress reaches 100% after all 4 rooms
- [ ] Seller tool sells valuables with hover price
