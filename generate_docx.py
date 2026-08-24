import docx
from docx.shared import Inches, Pt, RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.enum.table import WD_TABLE_ALIGNMENT, WD_ALIGN_VERTICAL
from docx.oxml import parse_xml, OxmlElement
from docx.oxml.ns import nsdecls, qn

def create_element(name):
    return OxmlElement(name)

def set_cell_background(cell, fill_hex):
    tcPr = cell._element.get_or_add_tcPr()
    shd = parse_xml(f'<w:shd {nsdecls("w")} w:fill="{fill_hex}"/>')
    tcPr.append(shd)

def set_cell_margins(cell, top=100, bottom=100, left=150, right=150):
    tcPr = cell._element.get_or_add_tcPr()
    tcMar = OxmlElement('w:tcMar')
    for m, val in [('w:top', top), ('w:bottom', bottom), ('w:left', left), ('w:right', right)]:
        node = OxmlElement(m)
        node.set(qn('w:w'), str(val))
        node.set(qn('w:type'), 'dxa')
        tcMar.append(node)
    tcPr.append(tcMar)

def add_checkbox_row(table, task_num, title, description, details):
    row = table.add_row()
    
    # Set height for the row
    trPr = row._element.get_or_add_trPr()
    trHeight = OxmlElement('w:trHeight')
    trHeight.set(qn('w:val'), '1400')  # height in dxa
    trHeight.set(qn('w:hRule'), 'atLeast')
    trPr.append(trHeight)
    
    c0 = row.cells[0]
    c1 = row.cells[1]
    c2 = row.cells[2]
    
    # Margins and background
    for cell in row.cells:
        set_cell_margins(cell, top=120, bottom=120, left=180, right=180)
        cell.vertical_alignment = WD_ALIGN_VERTICAL.CENTER
    
    # Task Number & Checkbox
    p0 = c0.paragraphs[0]
    p0.alignment = WD_ALIGN_PARAGRAPH.CENTER
    run_box = p0.add_run("☐\n")
    run_box.font.name = 'MS Gothic'  # Best for check box symbol rendering
    run_box.font.size = Pt(20)
    run_box.font.bold = True
    run_box.font.color.rgb = RGBColor(10, 37, 64)
    
    run_num = p0.add_run(f"Task {task_num}")
    run_num.font.name = 'Segoe UI'
    run_num.font.size = Pt(9)
    run_num.font.bold = True
    run_num.font.color.rgb = RGBColor(113, 128, 150)
    
    # Title & Description
    p1 = c1.paragraphs[0]
    p1_title = p1.add_run(f"{title}\n")
    p1_title.font.name = 'Segoe UI'
    p1_title.font.size = Pt(11)
    p1_title.font.bold = True
    p1_title.font.color.rgb = RGBColor(45, 55, 72)
    
    p1_desc = p1.add_run(description)
    p1_desc.font.name = 'Segoe UI'
    p1_desc.font.size = Pt(9.5)
    p1_desc.font.color.rgb = RGBColor(74, 85, 104)
    
    # Technical Details
    p2 = c2.paragraphs[0]
    p2_details = p2.add_run(details)
    p2_details.font.name = 'Consolas'
    p2_details.font.size = Pt(8.5)
    p2_details.font.color.rgb = RGBColor(9, 90, 120)
    
    # Borders
    for cell in row.cells:
        tcPr = cell._element.get_or_add_tcPr()
        borders = parse_xml(
            f'<w:tcBorders {nsdecls("w")}>'
            f'<w:top w:val="single" w:sz="4" w:space="0" w:color="E2E8F0"/>'
            f'<w:bottom w:val="single" w:sz="4" w:space="0" w:color="E2E8F0"/>'
            f'<w:left w:val="none"/>'
            f'<w:right w:val="none"/>'
            f'</w:tcBorders>'
        )
        tcPr.append(borders)

def set_table_header(row, title1, title2, title3):
    # Set background color
    for i, cell in enumerate(row.cells):
        set_cell_background(cell, "0A2540")  # Dark blue Navy
        set_cell_margins(cell, top=140, bottom=140, left=180, right=180)
        cell.vertical_alignment = WD_ALIGN_VERTICAL.CENTER
        
        # Remove cell borders
        tcPr = cell._element.get_or_add_tcPr()
        borders = parse_xml(
            f'<w:tcBorders {nsdecls("w")}>'
            f'<w:top w:val="none"/>'
            f'<w:bottom w:val="single" w:sz="12" w:space="0" w:color="0A2540"/>'
            f'<w:left w:val="none"/>'
            f'<w:right w:val="none"/>'
            f'</w:tcBorders>'
        )
        tcPr.append(borders)
        
    p0 = row.cells[0].paragraphs[0]
    p0.alignment = WD_ALIGN_PARAGRAPH.CENTER
    r0 = p0.add_run(title1)
    r0.font.name = 'Segoe UI'
    r0.font.bold = True
    r0.font.size = Pt(10)
    r0.font.color.rgb = RGBColor(255, 255, 255)
    
    p1 = row.cells[1].paragraphs[0]
    r1 = p1.add_run(title2)
    r1.font.name = 'Segoe UI'
    r1.font.bold = True
    r1.font.size = Pt(10)
    r1.font.color.rgb = RGBColor(255, 255, 255)
    
    p2 = row.cells[2].paragraphs[0]
    r2 = p2.add_run(title3)
    r2.font.name = 'Segoe UI'
    r2.font.bold = True
    r2.font.size = Pt(10)
    r2.font.color.rgb = RGBColor(255, 255, 255)

def main():
    doc = docx.Document()
    
    # Page setup
    section = doc.sections[0]
    section.page_width = Inches(8.5)
    section.page_height = Inches(11.0)
    section.top_margin = Inches(0.75)
    section.bottom_margin = Inches(0.75)
    section.left_margin = Inches(0.75)
    section.right_margin = Inches(0.75)
    
    # -------------------------------------------------------------
    # DOCUMENT HEADER / TITLE
    # -------------------------------------------------------------
    title_p = doc.add_paragraph()
    title_p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    title_run = title_p.add_run("HOARDER HERO\n")
    title_run.font.name = 'Segoe UI'
    title_run.font.size = Pt(28)
    title_run.font.bold = True
    title_run.font.color.rgb = RGBColor(10, 37, 64) # Navy
    
    sub_run = title_p.add_run("Unity 6.4 standalone VR Developer Checklist & Roadmap\n")
    sub_run.font.name = 'Segoe UI'
    sub_run.font.size = Pt(14)
    sub_run.font.bold = True
    sub_run.font.color.rgb = RGBColor(113, 128, 150) # Cool grey
    
    meta_p = doc.add_paragraph()
    meta_p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    meta_p.paragraph_format.space_after = Pt(24)
    
    meta_run1 = meta_p.add_run("Client: ")
    meta_run1.font.name = 'Segoe UI'
    meta_run1.font.size = Pt(10)
    meta_run1.font.bold = True
    
    meta_run2 = meta_p.add_run("toiahgordon  |  ")
    meta_run2.font.name = 'Segoe UI'
    meta_run2.font.size = Pt(10)
    
    meta_run3 = meta_p.add_run("Developer: ")
    meta_run3.font.name = 'Segoe UI'
    meta_run3.font.size = Pt(10)
    meta_run3.font.bold = True
    
    meta_run4 = meta_p.add_run("Jarif Haque  |  ")
    meta_run4.font.name = 'Segoe UI'
    meta_run4.font.size = Pt(10)
    
    meta_run5 = meta_p.add_run("Engine: ")
    meta_run5.font.name = 'Segoe UI'
    meta_run5.font.size = Pt(10)
    meta_run5.font.bold = True
    
    meta_run6 = meta_p.add_run("Unity 6.4 LTS (Vulkan / URP Render Graph)")
    meta_run6.font.name = 'Segoe UI'
    meta_run6.font.size = Pt(10)
    meta_run6.font.color.rgb = RGBColor(220, 100, 0)
    
    # Intro/Instructions
    intro_p = doc.add_paragraph()
    intro_p.paragraph_format.space_after = Pt(12)
    intro_p.paragraph_format.line_spacing = 1.15
    intro_run = intro_p.add_run(
        "INSTRUCTIONS FOR THE DEVELOPER: This Word document is a highly structured implementation manual and interactive "
        "checklist for building HOARDER HERO on standalone Meta Quest 2 & 3 VR. Each task is explicitly designed to leverage "
        "the advanced rendering and performance features of Unity 6.4 (such as the GPU Resident Drawer, URP Render Graph, "
        "and optimized single-pass stereoscopic processing). "
        "\n\n"
        "Print this document or open it in Microsoft Word to track progress. Mark each checkbox with a pen or click the checkbox "
        "digitally as you complete each task. Do not move to a subsequent Phase until all tasks in the prior Phase are checked and validated."
    )
    intro_run.font.name = 'Segoe UI'
    intro_run.font.size = Pt(10)
    intro_run.font.color.rgb = RGBColor(45, 55, 72)
    
    # Horizontal line
    p_hr = doc.add_paragraph()
    p_hr.alignment = WD_ALIGN_PARAGRAPH.CENTER
    hr_run = p_hr.add_run("━" * 50)
    hr_run.font.color.rgb = RGBColor(226, 232, 240)
    hr_run.font.size = Pt(8)
    
    # -------------------------------------------------------------
    # SECTION 1: GLOBAL UNITY 6.4 SETTINGS
    # -------------------------------------------------------------
    h1 = doc.add_heading(level=1)
    h1.paragraph_format.space_before = Pt(18)
    h1.paragraph_format.space_after = Pt(8)
    h1_run = h1.add_run("Section 1: Global Unity 6.4 & URP VR Configuration")
    h1_run.font.name = 'Segoe UI'
    h1_run.font.size = Pt(16)
    h1_run.font.bold = True
    h1_run.font.color.rgb = RGBColor(10, 37, 64)
    
    table1 = doc.add_table(rows=1, cols=3)
    table1.alignment = WD_TABLE_ALIGNMENT.CENTER
    table1.autofit = False
    
    col_widths = [Inches(1.0), Inches(3.2), Inches(2.8)]
    for i, col in enumerate(table1.columns):
        col.width = col_widths[i]
        
    set_table_header(table1.rows[0], "STATUS", "TASK DESCRIPTION", "UNITY 6.4 COMPILATION SPECS")
    
    add_checkbox_row(
        table1, "0.1",
        "Target Android & ASTC Texture Setup",
        "Switch build platform to Android. Set texture compression globally to ASTC. Set Color Space to Linear.",
        "File -> Build Settings -> Android\nPlayer Settings -> Player -> Other -> Color Space: Linear\nTexture Compression: ASTC"
    )
    
    add_checkbox_row(
        table1, "0.2",
        "Enable Vulkan API & Multithreaded Rendering",
        "Disable Auto Graphics API. Put Vulkan first. Enable Multithreaded Rendering and Static/Dynamic Batching.",
        "Player Settings -> Other Settings\n- Graphics APIs: Vulkan (Primary)\n- Multithreaded Rendering: ON\n- Static/Dynamic Batching: ON"
    )
    
    add_checkbox_row(
        table1, "0.3",
        "GPU Resident Drawer & Render Graph Configuration",
        "Leverage the brand new Unity 6.4 GPU Resident Drawer to drastically reduce CPU draw call bottlenecks by offloading rendering submissions to the GPU.",
        "URP Asset -> Rendering -> GPU Resident Drawer: Enabled\nEnsure dynamic items use GPU Instanced Materials where possible."
    )
    
    add_checkbox_row(
        table1, "0.4",
        "Configure Single Pass Instanced & FFR",
        "Set Stereo Rendering Mode to Single Pass Instanced. Set Fixed Foveated Rendering to HIGH via Oculus XR SDK to optimize GPU overhead.",
        "XR Plugin Management -> OpenXR -> Play Mode -> Stereo Rendering Mode: Single Pass Instanced\nOculus/Meta XR: Foveated Rendering -> High"
    )
    
    doc.add_page_break()
    
    # -------------------------------------------------------------
    # SECTION 2: PHASE 1
    # -------------------------------------------------------------
    h2 = doc.add_heading(level=1)
    h2.paragraph_format.space_before = Pt(12)
    h2.paragraph_format.space_after = Pt(8)
    h2_run = h2.add_run("Section 2: Phase 1 — Planning & Core Prototype (Weeks 1-3)")
    h2_run.font.name = 'Segoe UI'
    h2_run.font.size = Pt(16)
    h2_run.font.bold = True
    h2_run.font.color.rgb = RGBColor(10, 37, 64)
    
    table2 = doc.add_table(rows=1, cols=3)
    table2.alignment = WD_TABLE_ALIGNMENT.CENTER
    table2.autofit = False
    for i, col in enumerate(table2.columns):
        col.width = col_widths[i]
        
    set_table_header(table2.rows[0], "STATUS", "TASK DESCRIPTION", "TECHNICAL & CLASS NAMES")
    
    add_checkbox_row(
        table2, "1.1",
        "Unity 6.4 XR Origin & Input Action Setup",
        "Install XR Interaction Toolkit 3.0 via Package Manager. Instantiate an XR Origin (VR Rig) in the scene. Bind Input Action maps for Quest Controllers (grip, trigger, primary, analog sticks).",
        "Package: com.unity.xr.interaction.toolkit\nObject: XR Origin (XR Rig)\nPrefabs: LeftHand Controller, RightHand Controller"
    )
    
    add_checkbox_row(
        table2, "1.2",
        "Comfort Locomotion Integration",
        "Implement Teleportation Provider for standard locomotion. Install Continuous Movement Provider with snap turning. Write a speed-based visual vignette post-process for locomotion comfort.",
        "Component: TeleportationProvider.cs\nComponent: ActionBasedSnapTurnProvider.cs\nScript: LocomotionVignetteController.cs"
    )
    
    add_checkbox_row(
        table2, "1.3",
        "Base Grab Interactable & Controller Haptics",
        "Create a base script for all pickup items in the house. Implement dynamic haptics upon hand proximity and grab.",
        "Script: BaseInteractableItem.cs\nInherits: XRGrabInteractable\nAPIs: SendHapticImpulse(amplitude, duration)"
    )
    
    add_checkbox_row(
        table2, "1.4",
        "Trash Bin Trigger Zone & Trash Disposal Mechanics",
        "Implement a static trash bag and trash bin that accepts items tagged 'Trash'. Play physical collapse sound, spawn puff-of-dust particles, destroy the item, and trigger progression events.",
        "Script: TrashDisposalZone.cs\nTrigger: OnTriggerEnter(Collider other)\nEvent: GameEvent OnTrashDisposed"
    )
    
    add_checkbox_row(
        table2, "1.5",
        "Player Utility Belt Inventory Sockets",
        "Implement a physical floating belt rig tied to the player's camera rotation on the Y-axis. Add rigid socket positions for Sponge, Roller, Hammer, and Tablet.",
        "Prefabs: UtilityBeltRig\nComponents: XRSocketInteractor.cs\nScript: InventorySocketSync.cs"
    )
    
    add_checkbox_row(
        table2, "1.6",
        "Prototype Bedroom Blockout & Art Test",
        "Set up a 3x4 meter greybox bedroom. Place 30 basic test items. Conduct a test lighting bake in Unity 6.4 using Progressive GPU Lightmapper. Verify stable 72/90 FPS in headset.",
        "Scene: Level0_Prototype_Bedroom\nLightmap: Progressive GPU (Direct/Indirect/AO)\nResolution: 20 texels/unit"
    )
    
    doc.add_page_break()
    
    # -------------------------------------------------------------
    # SECTION 3: PHASE 2
    # -------------------------------------------------------------
    h3 = doc.add_heading(level=1)
    h3.paragraph_format.space_before = Pt(12)
    h3.paragraph_format.space_after = Pt(8)
    h3_run = h3.add_run("Section 3: Phase 2 — First Full Level & Core Systems (Weeks 4-8)")
    h3_run.font.name = 'Segoe UI'
    h3_run.font.size = Pt(16)
    h3_run.font.bold = True
    h3_run.font.color.rgb = RGBColor(10, 37, 64)
    
    table3 = doc.add_table(rows=1, cols=3)
    table3.alignment = WD_TABLE_ALIGNMENT.CENTER
    table3.autofit = False
    for i, col in enumerate(table3.columns):
        col.width = col_widths[i]
        
    set_table_header(table3.rows[0], "STATUS", "TASK DESCRIPTION", "TECHNICAL & CLASS NAMES")
    
    add_checkbox_row(
        table3, "2.1",
        "Item Classification, Ghost Meshes & Sorting Logic",
        "Classify items: Trash, Valuables, Organize, Repair. Create visual ghost-mesh guides that light up green on correct shelves when sorting objects.",
        "Enum: ItemCategory { Trash, Valuable, Organize, Repair }\nScript: ItemProperties.cs\nScript: OrganizeTargetZone.cs"
    )
    
    add_checkbox_row(
        table3, "2.2",
        "Ultra-Performant VR Wall-Scrubbing System",
        "Develop a custom URP shader using Vertex Colors to wipe dirt. Moving the physical sponge over the dirty surface paints vertex colors to transparent, revealing clean wall textures underneath.",
        "Shader: Custom/URP_DirtVertexScrub\nScript: ScrubInteractable.cs\nMethod: UpdateVertexColors(Vector3 contactPt, float radius)"
    )
    
    add_checkbox_row(
        table3, "2.3",
        "Physics Repair Hammer Mechanics",
        "Implement structural repair mechanics. Striking broken furniture meshes with the physical Hammer swaps the mesh with a healthy repaired mesh after 3 hits, playing haptic bursts.",
        "Script: RepairableObject.cs\nScript: RepairTool.cs\nVariables: int hitsToRepair = 3, GameObject repairedMesh"
    )
    
    add_checkbox_row(
        table3, "2.4",
        "Wall Painting Mechanic",
        "Segment the walls of Level 1. Create a Paint Roller tool. Rubbing a color-loaded roller on a wall segment lerps the material color toward the active paint color based on collision duration.",
        "Script: PaintRoller.cs\nScript: WallPaintSegment.cs\nVariables: Color activePaintColor, float saturationAmount"
    )
    
    add_checkbox_row(
        table3, "2.5",
        "Furniture Placement & Tablet Deco Shop",
        "Implement a handheld world-space Tablet showing furniture catalogs. Selecting items projects a valid-snapping green holographic raycast grid. Placing items spawns real prefabs and subtracts funds.",
        "Script: DecoratorTabletController.cs\nPrefab: HolographicPlacementPointer\nDatabase: ScriptableObject FurnitureDatabase"
    )
    
    add_checkbox_row(
        table3, "2.6",
        "Level 1: 4-Room House Architecture & Baking",
        "Assemble Level 1 (Kitchen, Living, Bed, Bath). Populate with 100+ items. Bake shadows utilizing Progressive Lightmapper with light probes placed at 1.5-meter intervals for dynamic VR objects.",
        "Scene: Level1_SuburbanHouse\nTarget Draw Calls: < 150 (in VR view)\nLightProbes: Dynamic dynamic-item specular probes"
    )
    
    add_checkbox_row(
        table3, "2.7",
        "Event-Driven Progress Tracker & JSON Save System",
        "Create progression manager that aggregates events. Write serializable file-saving pipeline writing/reading binary/JSON profiles.",
        "Script: ProgressionManager.cs\nScript: SaveSystem.cs\nPath: Application.persistentDataPath/profile.json"
    )
    
    add_checkbox_row(
        table3, "2.8",
        "Player Hub PC & Interactive Upgrade Shop",
        "Create a small base office. Add an interactive desk PC showing upgrade paths: faster sponge, bigger bag, high-power washing, and buyable houses.",
        "Scene: Level_PlayerHubOffice\nScript: LaptopShopInteraction.cs\nUpgrades: MegaBag, HeavyHammer, UltraSponge"
    )
    
    doc.add_page_break()
    
    # -------------------------------------------------------------
    # SECTION 4: PHASE 3
    # -------------------------------------------------------------
    h4 = doc.add_heading(level=1)
    h4.paragraph_format.space_before = Pt(12)
    h4.paragraph_format.space_after = Pt(8)
    h4_run = h4.add_run("Section 4: Phase 3 — Polish, Levels & VR Co-op (Weeks 9-12)")
    h4_run.font.name = 'Segoe UI'
    h4_run.font.size = Pt(16)
    h4_run.font.bold = True
    h4_run.font.color.rgb = RGBColor(10, 37, 64)
    
    table4 = doc.add_table(rows=1, cols=3)
    table4.alignment = WD_TABLE_ALIGNMENT.CENTER
    table4.autofit = False
    for i, col in enumerate(table4.columns):
        col.width = col_widths[i]
        
    set_table_header(table4.rows[0], "STATUS", "TASK DESCRIPTION", "TECHNICAL & CLASS NAMES")
    
    add_checkbox_row(
        table4, "3.1",
        "Level 2: 2-Story Suburban House",
        "Implement a larger 6-room 2-story property. Add heavy trash items (refrigerators, metal scrap) which demand an XR Grab socket configuration requiring two hands to successfully lift.",
        "Scene: Level2_TwoStoryHouse\nComponent: XRGrabInteractable (Set to Two-Handed)\nCollider: Complex stairs collision checks"
    )
    
    add_checkbox_row(
        table4, "3.2",
        "Level 3: Severely Cluttered Hoarder Estate",
        "Design the massive 8-room estate. Introduce specialized hazardous waste requiring a face-mask visual shader overlay and heavy toxic visual overlays.",
        "Scene: Level3_HoarderEstate\nScript: HazardZoneDetector.cs\nPostProcess: GasMaskLensOverlay"
    )
    
    add_checkbox_row(
        table4, "3.3",
        "Multiplayer Co-op Lobby & Avatar Sync",
        "Establish Photon Fusion lobbies in Shared Mode. Synchronize head and hands over network transforms to deliver lightweight player avatars without rendering lags.",
        "Plugin: Photon Fusion (Shared Mode)\nPrefabs: NetworkPlayerAvatar\nComponents: NetworkTransform.cs (for Head/Hands)"
    )
    
    add_checkbox_row(
        table4, "3.4",
        "State Event Network Synchronization (Quest Optimized)",
        "Optimize bandwidth: Grabbable items remain local physics assets. Send a lightweight network RPC when items are binned. Sync painted segments every 500ms.",
        "Script: NetworkTrashSync.cs\nMethod: [Rpc(RpcSources.All, RpcTargets.StateAuthority)] RPC_DisposeTrash()\nSync Array: [Networked] float[] paintedSegments"
    )
    
    add_checkbox_row(
        table4, "3.5",
        "Dynamic Interaction Audio & 3D HRTF Spatialization",
        "Modulate vacuuming, scrubbing, and painting audio pitch and volume based on physics hand speed. Enable Oculus Spatializer plugin.",
        "Script: SpeedModulatedAudio.cs\nAPI: AudioSource.pitch = Math.Clamp(...)\nSpatializer: Oculus Spatializer / Microsoft HRTF Spatializer"
    )
    
    add_checkbox_row(
        table4, "3.6",
        "Controller Haptics Integration",
        "Write a robust static helper script to broadcast complex physical vibrations for scrubbing, heavy hammer hits, and continuous power washer streams.",
        "Script: VRHapticManager.cs\nMethod: SendHaptics(XRController controller, float amp, float dur)"
    )
    
    add_checkbox_row(
        table4, "3.7",
        "Timed Challenge & Relax Mode Systems",
        "Integrate wrist-mounted timer count down, star awards multipliers, and high-stress audio alarms. Implement a chill Relax Mode with no timers.",
        "Script: ChallengeModeTimer.cs\nUI: WristTimerCanvas\nScriptableObject: ContractRewards"
    )
    
    doc.add_page_break()
    
    # -------------------------------------------------------------
    # SECTION 5: PHASE 4
    # -------------------------------------------------------------
    h5 = doc.add_heading(level=1)
    h5.paragraph_format.space_before = Pt(12)
    h5.paragraph_format.space_after = Pt(8)
    h5_run = h5.add_run("Section 5: Phase 4 — Optimization & Handover (Weeks 13-14)")
    h5_run.font.name = 'Segoe UI'
    h5_run.font.size = Pt(16)
    h5_run.font.bold = True
    h5_run.font.color.rgb = RGBColor(10, 37, 64)
    
    table5 = doc.add_table(rows=1, cols=3)
    table5.alignment = WD_TABLE_ALIGNMENT.CENTER
    table5.autofit = False
    for i, col in enumerate(table5.columns):
        col.width = col_widths[i]
        
    set_table_header(table5.rows[0], "STATUS", "TASK DESCRIPTION", "TECHNICAL & CLASS NAMES")
    
    add_checkbox_row(
        table5, "4.1",
        "GPU/CPU Profiling & OVR Metrics Setup",
        "Establish an APK build profiling setup. Monitor render timings using Unity Profiler and Oculus OVR Metrics Tool. Address garbage collection leaks.",
        "Profiler: Unity Profiler (Deep Profile disabled)\nTool: Oculus OVR Metrics Tool\nTarget Frame Time: < 13.8ms (Quest 2), < 11.1ms (Quest 3)"
    )
    
    add_checkbox_row(
        table5, "4.2",
        "Collision Matrix & Rigidbody Optimization",
        "Set layer collision matrices so 'Trash' objects do not collide with other 'Trash' objects to prevent CPU thread spikes. Freeze dynamic objects when static.",
        "Edit -> Project Settings -> Physics\nMatrix: Layer 'Trash' x Layer 'Trash' (OFF)\nMethod: Set Rigidbody.isKinematic = true when at rest"
    )
    
    add_checkbox_row(
        table5, "4.3",
        "Atlas Generation & Mesh Optimizations",
        "Ensure all meshes have primitive box/sphere/capsule colliders or low-vertex convex colliders (max 16 vertices). Compile texture sheets into single Atlases.",
        "Tools: Unity Texture Packer / Atlas Generation\nColliders: Primitive Box & Sphere colliders only\nTriangles: Keep total scene rendering < 350,000 tris"
    )
    
    add_checkbox_row(
        table5, "4.4",
        "VR Comfort Calibration Setting Menu",
        "Assemble tablet interface allowing user customization: Teleport vs Smooth joystick, Snap turning angle selector, field-of-view vignette sliders.",
        "Prefab: ComfortConfigurationScreen\nSettings: PlayerPrefs.GetFloat('ComfortVignetteAmount')\nScript: ControllerSetupManager.cs"
    )
    
    add_checkbox_row(
        table5, "4.5",
        "Build Deployment & Meta App Lab Readiness",
        "Generate optimized release builds for Meta Quest 2 and 3 Standalone (.apk). Compile highly structured source code with developer instructions and handover documents.",
        "Platform: Android App Bundle (.aab) with Gradle\nSDKs: Meta XR Core SDK\nDocument: Developer_Handover_Guide.pdf"
    )
    
    # Save the document
    doc.save("HOARDER_HERO_Unity6_Developer_Roadmap.docx")
    print("HOARDER_HERO_Unity6_Developer_Roadmap.docx generated successfully!")

if __name__ == "__main__":
    main()
