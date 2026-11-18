# Compact temple jungle — 2026-11-02

The current temple scene now has a narrow jungle belt following the temple precinct boundary. Tree bases occupy approximately 35–40 metres of outward planting depth, with canopy overhang. It is a surrounding strip with a few inner garden pockets, not a separate large forest map. The main approach, side-hall connection and treasure route remain open.

The teammate's screenshot guided the deep green foliage, dark brown trunks, hanging vines, ferns, buttress roots and brown forest floor. Existing Poly Haven CC0 scans were reused. Nine separate shaded vegetation material copies were created; original material assets were not edited. Twelve ground renderers now use a copied brown scanned forest-floor material. Architecture, six towers, battle remnants, global lighting, cameras and gameplay were preserved.

Added: 184 canopy trees plus 88 lower-canopy trees, 844 fern groups, 59 exposed-root groups, mossy rock groups, 816 thin hanging vines and 5,688 small fallen leaves. The original trees keep their transforms. Shared meshes and instanced materials are reused; added tree LOD groups cull small distant trees. This is not a platform performance certification and does not add a full low-poly LOD chain.

## Integration with the teammate's environment

`CompactTempleJungle.prefab` contains the new surrounding belt and its local authored scenery. Its origin matches the current temple scene's world origin. If the temple is moved or rotated for integration, transform the temple and this surrounding prefab together under a shared parent. Do not add the prefab again to this scene: its contents are already present.

The original scanned foreground vegetation is outside the new prefab and now references the shaded copies in this folder. When transferring the full temple scene, include those existing vegetation objects too. Reuse the shaded material copies for compatible foliage and bark in the destination project; do not change its shared materials blindly. Forest floor material uses the existing scanned world-space URP shader. Carry the material and shader dependencies when exporting/importing through Unity.

No teammate scene, prefabs or material files were supplied, so no actual teammate-project merge or exact material match has been performed. This is a visual theme match from the screenshot. Their lighting and colour grading can still affect the final appearance when the projects are combined. No paid or agreement-gated assets were downloaded.

## Preservation and recovery

Backup: workspace `Backups/CompactTempleJungle_20261102/BeforeCompactJungle.unity`. The initial audit protected 75,452 non-vegetation components with zero changes; the ground/understory refinement protected 77,193 components outside the intended edits with zero changes. Evidence is in workspace `TempleStoneEvidence/CompactJungleAudit.txt`, `CompactJungleBlendAudit.txt`, and `CompactJungleGameplay.txt`. Editor setup source: `Assets/Editor/CompactTempleJungle.cs`; both setup operations refuse duplicate additions.

Final physical gameplay verification passed over 1,053.8 metres including deliberate no-key backtracking, inscription, key collection, chest unlock, lid animation and completion HUD. The automatic inscription check now walks one metre closer to the tablet so its 0.8-metre waypoint tolerance cannot stop just outside the unchanged 4.5-metre interaction range. This changes only a verification waypoint, not normal movement or interaction rules. Its previous script is backed up beside the scene backup. The scene is saved with a closed chest, an uncollected key and six active tower structures.

## Additional dense canopy pass

Added a further 404 trees (307 perimeter infill and 97 trees around existing inner groves) plus 187 fern groups. The forest's planted boundary was not expanded. Additional rows interleave with existing trees within the same narrow belt. Entrance clearance, temple architectural bounds and the ancient chariot clusters were excluded before planting. All 77,205 existing components outside the jungle root were unchanged.

The new infill uses separate reduced copies of the existing CC0 tree meshes (39,647 and 26,753 vertices per model), retaining the shaded material theme. Original tree models and nearby detailed trees were preserved. The simplification script is workspace `densify_tree_assets.py`; the Unity placement source is `Assets/Editor/DenseTempleJungle.cs`. Reduced models live in `DenseModels/`. The surrounding prefab was refreshed. These copies reduce the cost of adding dense background trees but are not a substitute for target-device performance profiling.

Backup before this density pass: workspace `Backups/DenseTempleJungle_20261102/BeforeDensifying.unity`. Audit: `TempleStoneEvidence/DenseJungleAudit.txt`.

A final 77-tree foreground grove pass fills empty side areas inside the existing temple grounds, bringing this density update to 481 additional trees. It adds no colliders and preserves the central approach and chariot clearances. The physical treasure test passed after the main density pass, and the final grove pass changed no route collision geometry or gameplay components. Evidence: `DenseForegroundAudit.txt` and `DenseJungleGameplay.txt` in the workspace evidence folder. The surrounding prefab includes all density additions.

## Closed canopy and darker mood

The next pass fills the previously open ground inside the temple precinct, rather than only adding trees along its boundary. It places 1,271 overlapping upper-canopy trees, 606 lower-canopy trees and 2,343 ferns using the reduced CC0 tree copies and existing scanned fern. Actual downward ground raycasts exclude roofs, platforms and paving. It deliberately avoids treating the very broad bounds of batched battle decorations as a building footprint; that overly broad exclusion was responsible for large unplanted spaces. The central approach is retained and chariot centres keep a six-metre trunk placement clearance. No new tree or fern colliders were added. The planted outer boundary is unchanged.

The requested darker daylight mood reduces the directional light from intensity 2 to 1.05, lowers the tri-colour ambient light, and uses subdued neutral green-grey exponential-squared distance fog (density 0.00115). Quest lamp settings are unchanged. Lighting changes are scene settings; they are not carried inside the jungle-only prefab. Keep this in mind when integrating into a teammate's project with its own lighting.

Backup: workspace `Backups/ClosedCanopyJungle_20261102/BeforeClosedCanopy.unity`, with original lighting values in `OriginalLighting.txt`. The component audit protected 77,204 components outside the jungle root and intended directional light, with zero changes. Setup: `Assets/Editor/ClosedCanopyJungle.cs`. Evidence: workspace `TempleStoneEvidence/ClosedCanopyAudit.txt` and `ClosedCanopy_Overview.png`. The original six towers, architecture, cameras and quest objects remain intact.
