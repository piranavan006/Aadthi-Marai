# PIRANAA — Hero Temple Asset Blender Handoff

The scene uses meters at Unity scale (1 Unity unit = 1 meter). Build these as original, editable meshes and export FBX; do not bake the reference image into geometry or textures.

## Gateway, tower and deity niche

- **Gateway torana:** outer envelope about 29 m wide × 35 m high × 3–4 m deep, centered at the doorway. Keep the functioning wooden gate opening clear at roughly 18 m wide × 34 m high. Model a continuous horseshoe arch with deep undercuts, layered mouldings, readable relief bands, carved makara/naga motifs, chipped edges and a recessed upper deity niche. Separate relief, moulding, columns and keystone as named meshes for material control and LOD.
- **Upper gopuram:** a centered, tapering South Asian tier tower above the gate; base about 50–55 m wide, roughly 45–55 m tall, narrowing toward a distinct crown. Make 6–8 legible tiers with individually modeled cornices, kudu/shala niches and broken stone edges. It must read as a tower at the portrait camera angle, rather than a broad flat façade.
- **Deity sculpture:** original 4–5 m seated stone deity for the niche, with a recognizable silhouette and shallow architectural backing. Deliver the statue and backing separately. Use a neutral sculptural finish and no text or symbols that imply a specific deity unless intentionally authored.
- **Pillars and reliefs:** four substantial carved stone supports flanking the gate, with separate capitals, bases and relief panels. Preserve 2 m or more clear passage on both sides of the existing walkable centerline.

## Naga guardian pair

- Deliver **left and right** as separate but mirror-compatible guardian sculptures, each approximately 14–18 m high and 12–16 m wide including its coil; paired overall width around 40 m to match the current entrance. Heads face slightly inward toward the gate, with broad flared hoods, raised necks, open carved mouths and grounded coils.
- Use a continuous sculpted body with anatomically coherent S-curves. Model large readable scale rows, hood ribs, facial plates, nostrils, fangs and incised ornament; keep the sculptural stone treatment distinct from a living glossy snake.
- Provide LOD0 at 70–120k triangles per guardian, LOD1 at 25–35k, LOD2 at 8–12k, plus a simple gameplay collider mesh. Do not use cylinders, primitive curves or a low-poly proxy as the final model.

## Materials, UVs and export

- Use 0–1 UVs and separate material IDs for charcoal stone, warmer weathered granite, moss/dirt recesses, aged bronze accents and weathered gate wood.
- Deliver 2K maps per hero material: base color, tangent-space normal, roughness, ambient occlusion and metallic where needed. Pack AO/roughness/metallic only if channel conventions are documented. Keep stone roughness high and avoid broad glossy patches.
- Bake high-poly sculpt detail into normal/AO maps for the LODs. Keep a low-poly collision mesh without decorative projections. Use mesh names `PIRANAA_Torana_*`, `PIRANAA_Gopuram_Tier_##`, `PIRANAA_Deity_*`, and `PIRANAA_Naga_L/R_*`.
- Apply transforms, keep scale 1, set origin at the bottom center of each architectural module and at the ground contact point for each guardian. Export FBX in meters with clean normals, no embedded media, and no animation unless separately requested.
- Supply a short readme with source/license for every external texture or sculpt. Prefer assets whose license does not require accepting a separate marketplace agreement.

## Current Unity integration points

- Functional gate root: `Temple entrance gate` (keep its `TempleEntranceDoor` component and two colliders).
- Existing naga pair: `GIANT NAGA GUARDIANS • gateway-scale coiled cobras` beneath `NEW SACRED JUNGLE TEMPLE • 440m architecture`.
- Current temple facade: six `Massive tiered temple masonry` tiers near the gate; the upgrade scene tapers these existing real meshes for the hero composition.
- Import replacement FBXs into `Assets/Temple/VisualUpgrade/Models/`, preserve the named root anchors, and replace only the corresponding visual mesh renderers. Keep gameplay colliders and scripts on their existing roots.
