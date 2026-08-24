# 📂 HOARDER HERO — Unity 6 File & Asset Management Guide
**Professional Project Architecture & Organization Standard for VR Development**

Keeping your Unity project organized is critical during a 14-week game development cycle. Without strict structure, importing third-party assets, creating dozens of prefabs, and writing modular scripts will lead to messy dependencies, broken references, and slow build times.

This document establishes the official **Unity File & Asset Management Architecture** for *HOARDER HERO* in **Unity 6 LTS (Version 6000.4.11f1)** using **XR Interaction Toolkit 3.0**.

---

## 🏛️ The Root Folder Principle: Why `_HoarderHero`?

In Unity, when you import packages (like *XR Interaction Toolkit Starter Assets*, *TextMeshPro*, *Universal Render Pipeline assets*, or Asset Store environments), Unity creates root folders like `Assets/Samples/`, `Assets/TextMesh Pro/`, or `Assets/PolygonCity/`.

If you mix your own scripts and prefabs loosely in `Assets/`, they get lost among thousands of imported files.

### 🔑 The Solution: The Leading Underscore (`_`)
Create a root folder named **`_HoarderHero`** directly inside `Assets/`. 
In alphabetical sorting, an underscore `_` forces your folder to sit at the absolute **top** of the Unity Project window! All game-specific code, scenes, prefabs, and materials live exclusively inside this directory.

---

## 📁 Official Unity Folder Hierarchy

Inside **`Assets/_HoarderHero/`**, structure your folders exactly as follows:

```text
Assets/
 └── _HoarderHero/
      ├── 01_Scenes/
      │    ├── 01_Bedroom_Prototype.unity
      │    ├── 02_PlayerHubOffice.unity
      │    └── 03_Level1_SuburbanHouse.unity
      │
      ├── 02_Scripts/
      │    ├── Core/             (GameManager, SaveSystem, VRMenuTablet, VRFPSCounter)
      │    ├── Player/           (InventoryBeltSync, HandHaptics, LocomotionConfigs)
      │    ├── Interactions/     (BaseInteractableItem, ItemProperties, TrashDisposalZone)
      │    ├── Cleaning/         (SpongeRayCleaner, DirtyTargetObject, ScrubInteractable)
      │    ├── Repairing/        (RepairTool, RepairableObject)
      │    ├── Painting/         (PaintBucket, PaintRoller, WallPaintSegment)
      │    └── Decorating/       (DecoratorTabletController, HolographicPlacementPointer)
      │
      ├── 03_Prefabs/
      │    ├── Player/           (PFB_XROrigin_Player, PFB_EquipmentBelt, PFB_WristTablet)
      │    ├── Tools/            (PFB_Tool_Sponge, PFB_Tool_Hammer, PFB_Tool_PaintRoller)
      │    ├── Interactables/
      │    │    ├── Trash/       (PFB_Trash_SodaCan, PFB_Trash_PizzaBox, PFB_Trash_Bag)
      │    │    ├── Organize/    (PFB_Org_Book, PFB_Org_Trophy, PFB_Org_Shoe)
      │    │    └── Repairable/  (PFB_Rep_BrokenChair, PFB_Rep_BrokenCabinet)
      │    ├── Environment/      (PFB_WallPanel, PFB_TrashBin, PFB_OrganizeShelf)
      │    └── UI/               (PFB_UI_WorldCanvas, PFB_UI_Dashboard)
      │
      ├── 04_ScriptableObjects/
      │    ├── Items/            (SO_Item_Sponge, SO_Item_Hammer)
      │    └── Catalogs/         (SO_FurnitureDatabase, SO_Level1Config)
      │
      ├── 05_Materials/
      │    ├── Environment/      (MAT_Wall_White, MAT_Floor_Wood)
      │    ├── Tools/            (MAT_Sponge_Yellow, MAT_Hammer_Metal)
      │    ├── Cleaning/         (MAT_DirtStain_01, MAT_PaintLiquid)
      │    └── Holograms/        (MAT_Ghost_ValidGreen, MAT_Ghost_InvalidRed)
      │
      ├── 06_Shaders/
      │    ├── URP_DirtVertexScrub.shader
      │    └── URP_HologramPlacement.shader
      │
      ├── 07_Models/             (Raw 3D meshes imported from Blender / FBX / OBJ)
      │    ├── Architecture/
      │    ├── Furniture/
      │    ├── Tools/
      │    └── Trash/
      │
      ├── 08_Textures/           (Raw 2D PNG/TGA images)
      │    ├── Albedo/
      │    ├── Normal/
      │    └── Masks/
      │
      ├── 09_Audio/
      │    ├── SFX/              (SFX_SpongeWipe, SFX_HammerHit, SFX_CashRegister)
      │    └── Music/            (BGM_CozyCleanLoop)
      │
      └── 10_VFX/
           ├── PFB_VFX_Sparkles.prefab
           └── PFB_VFX_DustCloud.prefab
```

---

## 🏷️ Asset Naming Conventions (Prefix Rules)

To search efficiently in the Unity Editor search bar (e.g., typing `PFB_Tool` or `MAT_Wall`), always use strict uppercase prefixes:

| Asset Type | Prefix | Example Name | Purpose / Search Benefit |
| :--- | :--- | :--- | :--- |
| **Prefab** | `PFB_` | `PFB_Tool_Hammer.prefab` | Instantly filter all spawned prefabs vs raw meshes. |
| **Material** | `MAT_` | `MAT_Ghost_ValidGreen.mat` | Prevents confusion between textures and materials. |
| **Texture** | `TEX_` | `TEX_WallGrunge_Albedo.png` | Easy texture assignment in shader materials. |
| **Script (C#)** | *PascalCase* | `RepairTool.cs` | Class name **must exact match** filename in C#. |
| **ScriptableObject** | `SO_` | `SO_FurnitureCatalog.asset` | Distinguishes data containers from game objects. |
| **Sound Effect** | `SFX_` | `SFX_HammerHit.wav` | Quick audio clip lookup in AudioSources. |
| **Background Music** | `BGM_` | `BGM_CozyCleanLoop.mp3` | Separates music loops from short sound effects. |
| **Scene** | `SCN_` or Number | `01_Bedroom_Prototype.unity` | Numbers enforce clean ordering in Build Settings. |
| **VFX / Particle** | `VFX_` | `PFB_VFX_Sparkles.prefab` | Isolates particle system prefabs. |

---

## 🎮 Step-by-Step Guide: How to Set Up & Clean Your Project in Unity Editor

Follow these exact clicks right now in your Unity 6 Editor (`01_Bedroom_Prototype` scene):

### Step 1: Create the Master Hierarchy Folder
1. In the bottom **Project Window**, click on the root **`Assets`** folder in the left sidebar.
2. Right-click inside the empty space of the right panel -> **Create -> Folder**.
3. Type **`_HoarderHero`** and press **Enter**. Notice how it jumps to the very top!

### Step 2: Create the 10 Numbered Subfolders
1. Double-click to open **`_HoarderHero`**.
2. Right-click -> **Create -> Folder** -> Name it **`01_Scenes`**.
3. Repeat this exact process to create folders `02_Scripts`, `03_Prefabs`, `04_ScriptableObjects`, `05_Materials`, `06_Shaders`, `07_Models`, `08_Textures`, `09_Audio`, and `10_VFX`.

### Step 3: Organize Your Existing C# Scripts
1. Open **`02_Scripts`**. Inside it, create 7 subfolders: `Core`, `Player`, `Interactions`, `Cleaning`, `Repairing`, `Painting`, and `Decorating`.
2. Go to where your scripts currently sit (e.g., `Assets/Scripts/` or root `Assets/`).
3. Drag and drop them into their new modular subfolders inside `_HoarderHero/02_Scripts/`:
   * Drag `VRMenuTablet.cs`, `VRFPSCounter.cs` -> **`Core/`**
   * Drag `InventoryBeltSync.cs` -> **`Player/`**
   * Drag `ItemProperties.cs`, `BaseInteractableItem.cs`, `OrganizeTargetZone.cs`, `TrashDisposalZone.cs` -> **`Interactions/`**
   * Drag `SpongeRayCleaner.cs`, `DirtyTargetObject.cs`, `ScrubInteractable.cs` -> **`Cleaning/`**
   * Drag `RepairTool.cs`, `RepairableObject.cs` -> **`Repairing/`**
   * Drag `PaintBucket.cs`, `PaintRoller.cs`, `WallPaintSegment.cs` -> **`Painting/`**
*(Note: Moving scripts inside Unity Editor preserves all file GUIDs! Your script references on GameObjects in the scene will NOT disconnect or break!)*

### Step 4: Turn Your Scene Objects into Reusable Prefabs
Never leave modified gameplay objects solely inside a scene. Convert them into modular prefabs:
1. Open **`_HoarderHero/03_Prefabs/Tools/`**.
2. In your **Hierarchy window**, select your hammer object (`urethane_hammer`).
3. Rename it in the Inspector to **`PFB_Tool_Hammer`**.
4. Drag `PFB_Tool_Hammer` from the Hierarchy window directly down into the **`03_Prefabs/Tools/`** folder. It will turn **blue** in the Hierarchy, confirming it is now a reusable Prefab!
5. Repeat this for:
   * `Bottle/Paint_Roller` -> Rename to `PFB_Tool_PaintRoller` -> Drag to `03_Prefabs/Tools/`
   * `Sponge` -> Rename to `PFB_Tool_Sponge` -> Drag to `03_Prefabs/Tools/`
   * `Trash bin 1` -> Rename to `PFB_TrashBin` -> Drag to `03_Prefabs/Environment/`

---

## 💡 Best Practices for VR Prefab Management in Unity 6

1. **Always Unpack Third-Party Models Before Rigging:**
   If you download an FBX model from an Asset Store pack (like a table or bottle), do not attach VR scripts (`XRGrabInteractable`, `Rigidbody`) directly inside the read-only imported FBX. Instead:
   * Drag the model into your scene hierarchy.
   * Right-click the object in Hierarchy -> **Prefab -> Unpack Completely**.
   * Add your Colliders, Rigidbodies, and custom C# scripts (`ItemProperties.cs`).
   * Drag the object back into `_HoarderHero/03_Prefabs/Interactables/` to create your own clean, editable VR game prefab!

2. **Clean Up Model Import Settings (Quest Optimization):**
   Whenever you drag a 3D model into `07_Models/`, select it and in the Inspector:
   * In the **Model** tab: Uncheck **Import Cameras** and **Import Lights**. Uncheck **Read/Write Enabled** (unless using custom vertex mesh modification).
   * In the **Materials** tab: Set Location to **Use External Materials (Legacy)** or extract them into `05_Materials/`.
