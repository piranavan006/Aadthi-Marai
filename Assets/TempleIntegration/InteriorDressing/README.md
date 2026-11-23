# Furnished temple and movement speeds — 2026-11-16

User request: fill the empty temple, set running to exactly 5 m/s, and slightly increase walking. Work applied to JungleFreshStart / Assets/Scenes/JungleSanctuary_Temple.unity.

Saved movement: AadthiHeroMovement.runSpeed = 5, walkSpeed = 1.8. Existing controls and acceleration preserved.

Temple_Area / Lived-in temple - halls and worship details contains 54 dressing/light groups, 310 renderers, 104 static solid colliders, and four additional unshadowed warm point lights:
- Twelve tall brass lamps along the main hall, plus six sanctum lamps and four side-shrine lamps.
- Four existing-style dwarapala sculptures with stone plinths, facing the entrance.
- Eight main-hall offering tables and two sanctum offering tables with flower plates, ash bowls and water vessels.
- Six stone rest benches; two granite-linga side shrines with carved arches.
- Six suspended temple bells, two lotus floor inlays and subtle processional lines.

Existing stone materials, imported guardian sculpture geometry, sacred granite and lamp meshes were reused. Separate weathered interior-brass materials keep original assets intact. Main circulation route stays clear; decorations on the floor have no colliders. New shrine and furniture colliders use simple closed shapes.

Verified in advancing Play mode (212 frames): actual steady running 5.00003 m/s, walking 1.79997 m/s. All 429 sampled points across the central processional route were clear of new furnishings. All ground-level groups sat on the correct floor height. New solid colliders were enabled and non-trigger. Main and side gameplay views inspected.

Backup: TempleFurnishing/Backup/BeforeFurnishing.unity. The original spawn is preserved in the saved scene. A live temple preview may be left running for immediate inspection; stopping Play returns to that saved spawn.
