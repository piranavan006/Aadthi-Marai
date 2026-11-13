# Stone appearance and expanded temple precinct

Existing scene: Assets/Temple/Scenes/SacredJungleShivaTemple.unity

## Diagnosis
Scene View was already normal Shaded/Textured mode, with scene lighting on. The green appearance came from a mossy-rock albedo across the main architecture, green material tints, green ambient illumination, and green global fog (0.28,0.40,0.34; density 0.0027). It was not a selection/debug visualization.

## Materials
Eight separate architectural material assets were created here: aged grey ashlar, dark grey weathered stone, brown grey aged stone, neutral masonry, charcoal blocks, eroded mouldings, sparse moss ledges, deep charcoal recesses. These use the existing CC0 Poly Haven rock_surface and old_stone_wall albedo, normal and roughness/AO maps. Metallic is zero and smoothness is limited to 0.16. World-space mapping avoids stretching on the existing architecture. The architectural shader neutralizes green ambient contamination and reduces lighting color saturation locally; global illumination settings and vegetation shaders are unchanged.

Original materials and textures are not overwritten. Material slots were replaced on 4,908 existing architectural renderers, including towers, gateway piers, plinths, floors, stairs, pillars, mouldings, corridors, sanctum walls and fallen masonry. Environment cliffs, trees, ferns, jungle ground, pools, waterfalls, brass lamps, flames, Shivalingam and sacred markings were excluded. 128 pillar/pilaster material slots received a final solid-rock refinement to avoid small masonry patterns on carved shafts.

Normal Shaded mode and scene lighting remain enabled. Scene View fog preview is off to remove its strong green veil when reviewing stone. Global scene fog and all existing lights are preserved. At long distances, Game View still includes the original green environmental fog. Evidence renders use the same scene lighting with fog preview disabled, and are actual Unity renders.

## Buildings added at the user's follow-up request
A separate root named ADDED TEMPLE PRECINCT contains eight tower sanctuaries (two rows of four) and two pillared cloisters on existing unused ground behind the main temple. Each sanctuary has an open entrance, porch, stone stairs, walls, roof and tower. Existing temple geometry, scale, placement and design were not edited. No vegetation, terrain, scripts, gameplay cameras or existing colliders were changed. New buildings have their own static colliders. No new runtime scripts were added.

## Preservation and evidence
Scene and original material backups: ../../../../Backups/StoneAppearance_20261026 (workspace root Backups directory).
Evidence, renderer assignment CSV and preservation audits: workspace root TempleStoneEvidence directory.
Material pass: 31,927 existing components checked; 3,577 protected environment renderers checked; zero differences outside permitted architecture material slots.
Building expansion pass: zero changes to existing components.
New URP shader validation: zero shader compilation errors.

## Limits / missing assets
Existing scans provide generic stone surface detail and normal/roughness variation. Dedicated temple-specific carved relief scans, crack/cavity/curvature masks, lichen decals and matching sculpted damage assets are not present. Material changes do not create the reference photograph's deep geometric erosion or carvings. No watermarked reference image is used as a texture and no paid asset or agreement-gated asset was used.
