#!/usr/bin/env python3
"""Generate HOARDER_HERO_Object_Setup_Manual.docx from the setup content."""
from docx import Document
from docx.shared import Pt, Inches, RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.enum.table import WD_TABLE_ALIGNMENT

ACCENT = RGBColor(0x1F, 0x6F, 0x8B)   # teal
DARK   = RGBColor(0x22, 0x22, 0x22)
CODEBG = "F2F4F7"

doc = Document()

# ---- Base styles ----
normal = doc.styles["Normal"]
normal.font.name = "Calibri"
normal.font.size = Pt(11)
normal.font.color.rgb = DARK

for h, sz in [("Title", 28), ("Heading 1", 18), ("Heading 2", 14), ("Heading 3", 12)]:
    st = doc.styles[h]
    st.font.name = "Calibri"
    st.font.size = Pt(sz)
    st.font.color.rgb = ACCENT
    st.font.bold = True

def para(text, size=11, bold=False, italic=False, color=None, space_after=6):
    p = doc.add_paragraph()
    r = p.add_run(text)
    r.bold = bold
    r.italic = italic
    r.font.size = Pt(size)
    if color: r.font.color.rgb = color
    p.paragraph_format.space_after = Pt(space_after)
    return p

def bullet(text, bold_prefix=None):
    p = doc.add_paragraph(style="List Bullet")
    if bold_prefix:
        r = p.add_run(bold_prefix)
        r.bold = True
    p.add_run(text)
    p.paragraph_format.space_after = Pt(2)
    return p

def numbered(text, bold_prefix=None):
    p = doc.add_paragraph(style="List Number")
    if bold_prefix:
        r = p.add_run(bold_prefix)
        r.bold = True
    p.add_run(text)
    p.paragraph_format.space_after = Pt(2)
    return p

def code_block(text):
    for line in text.strip("\n").split("\n"):
        p = doc.add_paragraph()
        p.paragraph_format.space_after = Pt(0)
        r = p.add_run(line)
        r.font.name = "Consolas"
        r.font.size = Pt(10)
        shd = p._p.get_or_add_pPr().makeelement(
            "{http://schemas.openxmlformats.org/wordprocessingml/2006/main}shd",
            {"{http://schemas.openxmlformats.org/wordprocessingml/2006/main}val": "clear",
             "{http://schemas.openxmlformats.org/wordprocessingml/2006/main}color": "auto",
             "{http://schemas.openxmlformats.org/wordprocessingml/2006/main}fill": CODEBG})
        p._p.get_or_add_pPr().append(shd)
    doc.add_paragraph().paragraph_format.space_after = Pt(4)
    return

def make_table(rows, widths=None):
    t = doc.add_table(rows=len(rows), cols=len(rows[0]))
    t.style = "Light Grid Accent 1"
    t.alignment = WD_TABLE_ALIGNMENT.CENTER
    for ri, row in enumerate(rows):
        for ci, cell in enumerate(row):
            c = t.cell(ri, ci)
            c.text = ""
            pr = c.paragraphs[0]
            r = pr.add_run(cell)
            r.font.size = Pt(10)
            if ri == 0:
                r.bold = True
                r.font.color.rgb = RGBColor(0xFF, 0xFF, 0xFF)
    return t

# ============ TITLE ============
title = doc.add_paragraph()
tr = title.add_run("HOARDER HERO")
tr.bold = True
tr.font.size = Pt(30)
tr.font.color.rgb = ACCENT
title.alignment = WD_ALIGN_PARAGRAPH.CENTER

sub = doc.add_paragraph()
sr = sub.add_run("Complete Object Setup Manual\nSet up every object category & system in the Unity Editor")
sr.italic = True
sr.font.size = Pt(13)
sr.font.color.rgb = DARK
sub.alignment = WD_ALIGN_PARAGRAPH.CENTER

para("Developer: Jarif Haque  |  Client: toiahgordon  |  Project: VR Home-Restoration Game (Unity 6 / Meta Quest)", 10, color=RGBColor(0x88,0x88,0x88))
doc.add_paragraph()

# ---- Global rules ----
doc.add_heading("Global Rules (apply to everything)", level=1)
bullet("Layer = Default on all objects (project rule).", "Layer: ")
bullet("All gameplay C# uses the namespace HoarderHero.Core.", "Namespace: ")
bullet("Scripts live in Assets/02_Scripts/<subfolder>/.", "Folders: ")
bullet("Trash = tag \u201CTrash\u201D  |  Valuable = tag \u201CValuable\u201D  |  Tools = tag \u201CTool\u201D  |  Hammer = tag \u201CHammer\u201D.", "Tags: ")
bullet("Cash & progress auto-flow: clean item → VRMenuTablet + RoomVolume.NotifyItemRemoved() → ProgressionManager.MarkRoomCleaned().", "Flow: ")

# ---- Quick reference table ----
doc.add_heading("Quick Reference \u2014 Which script goes on what", level=1)
make_table([
    ["Object", "Scripts to add", "Tag"],
    ["Trash", "ItemProperties (Trash) + BaseInteractableItem", "Trash"],
    ["Valuable", "ItemProperties (Valuable) + BaseInteractableItem", "Valuable"],
    ["Clutter", "ItemProperties (Trash) + BaseInteractableItem", "Trash"],
    ["Organize item", "ItemProperties (Organize) + BaseInteractableItem", "\u2014"],
    ["Organize shelf", "OrganizeTargetZone", "\u2014"],
    ["Stain", "DirtyTargetObject", "\u2014"],
    ["Wall (paint)", "WallPaintSegment", "\u2014"],
    ["Paint bucket", "PaintBucket", "Tool (optional)"],
    ["Paint roller", "PaintRoller + BaseInteractableItem", "Tool"],
    ["Repairable", "RepairableObject", "\u2014"],
    ["Hammer", "RepairTool + BaseInteractableItem", "Hammer"],
    ["Sponge", "SpongeRayCleaner + BaseInteractableItem", "Tool"],
    ["Decorator tablet", "DecoratorTabletController", "Tool"],
    ["Trash bin", "TrashDisposalZone", "\u2014"],
    ["Room", "RoomVolume + ItemScatterer + StainPlacer", "\u2014"],
    ["Belt", "InventoryBeltSync (+ XRSocketInteractor children)", "\u2014"],
])
doc.add_paragraph()

# ---- 1 Core ----
doc.add_heading("1. Core Scripts (attach to many objects)", level=1)
para("These two go on most interactable items.")
make_table([
    ["Script", "Where", "Why"],
    ["ItemProperties.cs", "Any item you interact with", "Sets Category, ItemID, CleanupValue, PurchaseCost, RequiresTwoHands."],
    ["BaseInteractableItem.cs", "Any grabbable item", "Makes it grabbable (XRGrabInteractable) + haptics + drop sounds. Auto-adds Rigidbody + AudioSource."],
])
doc.add_paragraph()
para("BaseInteractableItem defaults:", bold=True)
bullet("Movement Type = Instantaneous (anti-shake).")
bullet("Collision Detection = Continuous.")

# ---- 2 Trash ----
doc.add_heading("2. Trash (bin it)", level=1)
para("Goal: item you throw into the TrashBin. Setup per trash object:")
numbered("Add Box Collider (Is Trigger OFF) + Rigidbody (Use Gravity ON, Is Kinematic OFF).")
numbered("Add ItemProperties → Category = Trash, ItemID = soda/can/box, CleanupValue = cash reward.")
numbered("Add BaseInteractableItem.")
numbered("Set Tag = \u201CTrash\u201D (ItemProperties auto-sets it in Start, but set it manually too).")
numbered("Make it a prefab (PFB_Trash_...), then drop into ItemScatterer → Trash pool.")
para("The bin: object with TrashDisposalZone.cs + a trigger Collider + AudioSource. It vacuums tagged-Trash items in, plays sound, spawns dust, adds cash, and calls RoomVolume.NotifyItemRemoved().", 10, italic=True)

# ---- 3 Valuable ----
doc.add_heading("3. Valuable (sell it)", level=1)
para("Goal: item you don't bin \u2014 it pays cash (or belongs in a sell box).")
numbered("Add Box Collider (OFF) + Rigidbody (ON).")
numbered("Add ItemProperties → Category = Valuable, ItemID = watch/coin, CleanupValue = high cash (e.g. 50).")
numbered("Add BaseInteractableItem.")
numbered("Set Tag = \u201CValuable\u201D.")
numbered("Make prefab PFB_Val_... → drop into ItemScatterer → Valuable pool.")

# ---- 4 Clutter ----
doc.add_heading("4. Clutter (hoarder mess \u2014 acts as Trash)", level=1)
para("Goal: cardboard boxes / junk that makes rooms feel real. It behaves exactly like Trash (you bin it).")
numbered("Add Box Collider (OFF) + Rigidbody (ON).")
numbered("Add ItemProperties → Category = Trash (so it bins like trash), ItemID = cardboard/paper.")
numbered("Add BaseInteractableItem.")
numbered("Set Tag = \u201CTrash\u201D.")
numbered("Make prefab PFB_Clutter_... → drop into ItemScatterer → Clutter pool.")
para("Difference from Trash: purely visual variety. Functionally identical to Trash.", 10, italic=True)

# ---- 5 Organize ----
doc.add_heading("5. Organize (sort onto a shelf)", level=1)
para("Goal: item placed onto a target slot (book, trophy, shoe).")
numbered("Add Box Collider (OFF) + Rigidbody (ON).")
numbered("Add ItemProperties → Category = Organize, ItemID = book/trophy.")
numbered("Add BaseInteractableItem.")
numbered("Make prefab PFB_Org_... → drop into ItemScatterer → Organize pool.")
para("The shelf slot (the target):", bold=True)
numbered("Empty object on the shelf → Box Collider (Is Trigger ON, sized to item).")
numbered("Add OrganizeTargetZone.cs.")
numbered("Inspector: Target Item Prefab = your organize prefab. Snap Pivot = child empty marking exact position/rotation. Ghost Material = transparent hologram mat.")
numbered("Wire On Item Successfully Organized → add cash/progress.")
para("When the player holds the item near the slot, a green ghost appears; release → it snaps, freezes, disables grabbing.", 10, italic=True)

# ---- 6 Stain ----
doc.add_heading("6. Stain / Dirt (scrub with the sponge)", level=1)
para("Goal: surface grime on walls/floor/roof cleaned by the Sponge. Setup per stain prefab:")
numbered("Your stain is a 3D object (or 2D sprite) with a collider (BoxCollider or BoxCollider2D).")
numbered("Add DirtyTargetObject.cs (this is what makes the sponge clean it). Set Cash Reward, Progress Increment, Clean Sound, Dissolve Particle.")
numbered("Make it a prefab PFB_Stain.")
para("Scatter them:", bold=True)
numbered("On each Room, StainPlacer.cs → Stain Prefab slot = your stain prefab.")
numbered("Options: Stain Count, Min/Max Size, Resize Stains To Fit, Wall Surface Offset (raise to 0.15\u20130.2 if stains sink into walls).")
para("Cleaning it → DirtyTargetObject.DissolveAndClean() → cash + RoomVolume.NotifyItemRemoved().", 10, italic=True)

# ---- 7 Walls ----
doc.add_heading("7. Walls & Floor (paint + polish)", level=1)
para("Walls that paint:", bold=True)
numbered("Build wall as cube(s). Base mesh needs vertices (a subdivided plane works best for paint lerp; a cube works for color swap).")
numbered("Add WallPaintSegment.cs + Collider (Is Trigger ON) + AudioSource.")
numbered("Wire On Segment Fully Painted → cash/progress.")
numbered("Paint with PaintRoller dipped in PaintBucket (color lerp).")
para("Paint bucket: cylinder + child \u201Cliquid\u201D renderer + PaintBucket.cs (color) + trigger collider.", 10)
para("Paint roller: tool prefab + PaintRoller.cs + renderer of the roller cylinder.", 10)
para("Floor polish (Phase 3.3): keep floor with a dirty material; on RoomVolume.onRoomCleaned, swap to a polished material.", 10, italic=True)

# ---- 8 Repairable ----
doc.add_heading("8. Repairable (hammer it)", level=1)
para("Goal: broken furniture fixed with the hammer. Setup the object (e.g. Repairable_Desk_System):")
numbered("Parent empty object. Two child groups: Broken_State (visible at start) + Repaired_State (hidden at start).")
numbered("Parent gets Collider (Is Trigger ON) + AudioSource.")
numbered("Add RepairableObject.cs: Broken Mesh Group = Broken_State, Repaired Mesh Group = Repaired_State, Hits Required = 3, Minimum Strike Speed = 0.8, Hit Sound / Success Sound + particles.")
numbered("Wire On Object Fully Repaired → cash/progress.")
para("The hammer: tool prefab + RepairTool.cs + BaseInteractableItem + Tag = \u201CHammer\u201D.", 10, italic=True)
para("The hammer runs its own trigger scan and calls RepairableObject.RegisterStrikeFromTool(...) \u2014 this is what makes held swings work (kinematic fix).", 10, italic=True)

# ---- 9 Tools ----
doc.add_heading("9. Tools (belt + function)", level=1)
para("All tools: BaseInteractableItem + Tag = \u201CTool\u201D so the belt accepts them, plus their function script:")
make_table([
    ["Tool", "Function script"],
    ["Sponge", "SpongeRayCleaner.cs (point laser / scrub)"],
    ["Hammer", "RepairTool.cs"],
    ["Paint Roller", "PaintRoller.cs"],
    ["Paint Bucket", "PaintBucket.cs (Environment object; Tag Tool only if on belt)"],
    ["Decorator Tablet", "DecoratorTabletController.cs (browse + place furniture)"],
    ["Bug Spray", "(Phase 3.7, not built yet)"],
])
doc.add_paragraph()
para("Belt: InventoryBeltSync.cs (follows camera + only keeps Tool-tagged items). Sockets = XRSocketInteractor children.", 10, italic=True)

# ---- 10 Furniture ----
doc.add_heading("10. Furniture / Decoration (tablet shop)", level=1)
para("Data (ScriptableObjects):", bold=True)
numbered("Right-click → Create → HoarderHero → Furniture Item → name SO_Item_Sofa. Set itemID, displayName, category, price, solidPrefab (physical furniture prefab), optional customGhostPrefab.")
numbered("Create Create → HoarderHero → Furniture Catalog Database → SO_FurnitureCatalog → add your SO items to Available Items.")
para("The tablet:", bold=True)
numbered("Tablet object + DecoratorTabletController.cs (it's a BaseInteractableItem).")
numbered("Assign Catalog Database = SO_FurnitureCatalog, UI texts, materials.")
numbered("Controller nav: Y/X (left) next/previous, B/A (right) next/previous (auto via InputDevices).")
numbered("Index trigger places the item (deducts cash from VRMenuTablet).")

# ---- 11 Rooms ----
doc.add_heading("11. Rooms & Level (2.6)", level=1)
para("Each room (Kitchen / LivingRoom / Bedroom / Bathroom):")
numbered("Empty object under Level1_House → BoxCollider (Is Trigger ON) sized to the room.")
numbered("Add RoomVolume.cs → Room Name = e.g. \u201CKitchen\u201D. Wire onRoomCleaned → (later) polish floor / repair box / design phase.")
numbered("Add ItemScatterer.cs → assign Trash/Clutter/Valuable/Organize prefab pools + counts.")
numbered("Add StainPlacer.cs → assign stain prefab + counts.")
para("ItemScatterer + StainPlacer call RoomVolume.AddMess(...) automatically. Cleaning calls NotifyItemRemoved() → when 0, fires onRoomCleaned + ProgressionManager.MarkRoomCleaned(roomName).", 10, italic=True)

# ---- 12 Progression ----
doc.add_heading("12. Progression / Save / Shop (2.7)", level=1)
numbered("ProgressionManager.cs → on a ProgressionManager GameObject (DontDestroyOnLoad). Set Starting Cash + Available Upgrades.")
numbered("SaveSystem.cs → static helper, auto-used by ProgressionManager. Save path: Application.persistentDataPath/profile.json.")
numbered("UpgradeStation.cs → the office laptop shop. Grab laptop → index trigger → ToggleShop() → world-space canvas with one button per upgrade.")
numbered("VRMenuTablet.cs → the wrist watch; shows cash + progress; SetCash() used on load.")

# ---- Belt filter note ----
doc.add_heading("Note \u2014 Belt only holds tools (recent fix)", level=1)
para("InventoryBeltSync rejects anything not tagged Tool. Setup:")
numbered("Create the Tool tag once: Edit → Project Settings → Tags and Layers → Tags → + → name exactly Tool → Save.")
numbered("Tag your tools (Sponge, Hammer, Paint Roller, Decorator Tablet, Bug Spray) with Tool.")
numbered("Non-tools (trash, clutter, valuable, furniture, stains) must use a different tag.")
para("The script force-releases non-tools using socket.interactionManager.SelectExit(socket, interactable) \u2014 this is what stops trash from sticking.", 10, italic=True)

doc.add_paragraph()
foot = para("HOARDER HERO \u2014 Object Setup Manual  |  Jarif Haque \u2014 Level 1 Seller  |  Unity 6 (6000.4.11f1) / Meta Quest 2 & 3", 9, color=RGBColor(0x88,0x88,0x88))
foot.alignment = WD_ALIGN_PARAGRAPH.CENTER

doc.save("/home/user/HOARDER_HERO_Object_Setup_Manual.docx")
print("Saved: /home/user/HOARDER_HERO_Object_Setup_Manual.docx")
