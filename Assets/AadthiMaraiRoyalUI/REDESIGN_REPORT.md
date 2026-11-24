# AADTHI MARAI — Quiet Royal Manuscript Redesign

Implemented in the connected **ui** project, Unity **6000.0.84f1**.
Project: D:/game unicom/newwww/ui
Scene: Assets/AadthiMaraiRoyalUI/Scenes/RoyalManuscriptUI.unity

## Result

The existing UI hierarchy was restyled rather than replaced.
- Both serpent guardians and the cartoon tiger banner have been retired into an inactive hierarchy group. Navigation no longer reactivates them.
- A separate, small geometric royal seal is anchored to the upper-right corner.
- The flat illustrated background was replaced with editable 3D temple geometry: receding stone pillars, lintels, floor slabs, a distant doorway, and two bronze oil lamps.
- Warm point lights, soft shadows, subdued forest/charcoal ambient light, fog, restrained bloom, vignette, and sparse floating dust create depth.
- The central manuscript is narrower, with muted tan/brown palm-leaf texture, fine fibers, light seams, irregular edges, binding holes/cords, soft shadows, and thin bronze corners.
- Heavy wood bars were hidden. The title spacing was refined, and Home buttons now use dark wood, thin bronze edges and warm ivory text.
- Profile, character placeholders, guide, settings, dropdowns, inputs and HUD share the new palette.
- Visible TITLE PLACEHOLDER and PROCEDURAL ART STUDY captions were removed from player-facing screens. Character-unavailable warnings remain visible.
- No official logo was generated. AADTHI MARAI, ஆதி மறை and THE HIDDEN LEGACY remain editable title text.
- Existing navigation, validation, Player ID, local saves, localization, audio settings and character-selection warnings are preserved.

## Tamil title fix

The old opaque rectangle was traced to a transient Indic text RawImage with no valid texture.
RoyalIndicText now removes orphaned generated overlays, clears the native raster buffer before drawing, and only displays a shaped image when its texture is valid. Its active state remains stable between frames.
After saving, reloading and entering Play Mode, the Tamil title had exactly one valid shaped overlay and no opaque rectangle.

## Backup

The entire pre-redesign feature folder, including scene, prefabs, scripts, textures, fonts and earlier reports, was archived before modifications:
D:/game unicom/newwww/ui/RoyalUIBackups/BeforeQuietRedesign_20261117_111247.zip

Original SampleScene and gameplay/hero assets were not changed.
The user's existing saved profile, selected language and audio preferences were snapshotted before testing and restored afterward.

## Changed files

Paths below are relative to D:/game unicom/newwww/ui/.

### Modified
- Assets/AadthiMaraiRoyalUI/Scenes/RoyalManuscriptUI.unity
- Assets/AadthiMaraiRoyalUI/Prefabs/RoyalUIRoot.prefab
- Assets/AadthiMaraiRoyalUI/Prefabs/RoyalButton.prefab
- Assets/AadthiMaraiRoyalUI/Scripts/RoyalUI.cs — retired-decoration activation removed; the new seal follows menu/HUD visibility.
- Assets/AadthiMaraiRoyalUI/Scripts/RoyalIndicText.cs — transient overlay and raster-buffer fixes.
- Assets/AadthiMaraiRoyalUI/IMPLEMENTATION.md — links to this newer visual implementation.
- Assets/AadthiMaraiRoyalUI/Verification/FunctionalChecks.txt — rerun results; previous evidence retained in the backup.

### Added
- Assets/AadthiMaraiRoyalUI/Scripts/Editor/RoyalQuietRedesign.cs
- Assets/AadthiMaraiRoyalUI/Prefabs/QuietTempleAtmosphere.prefab
- Assets/AadthiMaraiRoyalUI/Art/Quiet/MutedPalmLeaf.png
- Assets/AadthiMaraiRoyalUI/Art/Quiet/QuietWoodGrain.png
- Assets/AadthiMaraiRoyalUI/Art/Quiet/AbstractRoyalSeal.png
- Assets/AadthiMaraiRoyalUI/Art/Quiet/SoftVignette.png
- Assets/AadthiMaraiRoyalUI/Art/Quiet/WeatheredStone.png
- Assets/AadthiMaraiRoyalUI/Art/Quiet/TempleStone.mat
- Assets/AadthiMaraiRoyalUI/Art/Quiet/TempleCutStone.mat
- Assets/AadthiMaraiRoyalUI/Art/Quiet/TempleFloor.mat
- Assets/AadthiMaraiRoyalUI/Art/Quiet/LampBronze.mat
- Assets/AadthiMaraiRoyalUI/Art/Quiet/LampFlame.mat
- Assets/AadthiMaraiRoyalUI/Art/Quiet/QuietTempleAtmosphere.asset
- Assets/AadthiMaraiRoyalUI/Verification/Quiet/
- Assets/AadthiMaraiRoyalUI/REDESIGN_REPORT.md

Unity .meta files and volume sub-assets were generated automatically.

## Tests and visual checks

**29/29 frame-paced Play Mode interaction checks passed after scene reload.**
The checks include EventSystem raycasts, actual button clicks, an actual language dropdown item, a slider track, validation, character preview selection, scrolling, navigation, hover animation, ID persistence, settings saves, and HUD language switching.

**Layout checks passed at both 1920×1080 and 1280×720**:
- Main buttons, profile inputs, Continue buttons, Settings Back, seal and HUD stay inside the screen.
- No snakes, cartoon banner, or development captions are visible.

Visually inspected:
- Home with clear Tamil title, 16:9 layout and temple lighting.
- English, Tamil and Sinhala profiles.
- Character placeholders, guide, settings and HUD preview.
- Settings/controls remain distinguishable from manuscript decoration.
- The saved-scene reload preserves correct Tamil rendering.

Evidence:
- Verification/Quiet/Home1920.png — final native Home capture
- Verification/Quiet/Home1280.png — 1280×720 Home
- Verification/Quiet/ProfileEnglish1080.png
- Verification/Quiet/ProfileTamilSettled1080.png
- Verification/Quiet/ProfileSinhala1080.png
- Verification/Quiet/CharactersNative.png
- Verification/Quiet/GuideNative.png
- Verification/Quiet/SettingsNative.png
- Verification/Quiet/HUDNative.png
- Verification/Quiet/FunctionalChecks.txt — 29 passing checks
- Verification/Quiet/LayoutChecks.txt — bounds and retired-decoration checks

Final post-reload/native-capture Console check: **zero errors**.

### MCP screenshot issue encountered

Unity MCP's ScreenshotUtility.cs logged recursive PlayerLoop errors and once captured only the 3D background. This was a capture-tool issue; those logs are archived in:
Verification/Quiet/MCPCaptureConsoleHistory.json

Remaining captures used Unity's native end-of-frame ScreenCapture API instead. No screenshot-package code was modified. A subsequent compilation/reload and native-capture test run returned no Console errors. A transient MCP WebSocket reconnect warning may remain in the session history.

## Artwork and verification limits

The new palm-leaf/wood/stone textures, geometric seal, and temple geometry are original procedural study assets, not final historically authenticated or photoreal artwork. Fine sculpted temple carvings, artist-authored materials, official logo, real explorer portraits/prefabs, gameplay scene and audio tracks are still unavailable.

The interface does not pretend placeholder explorers are playable. Start Game still presents the explicitly labelled missing-gameplay HUD preview until real gameplay integration is supplied.

The existing Windows-only Indic shaping supplement remains in use. Cross-platform shaping, a standalone executable build, real hero gameplay and historical/linguistic expert review were not verified.
