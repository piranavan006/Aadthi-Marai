# Natural, fuller tree foliage

Updated 2,775 existing tree mesh instances through four shared aligned mesh copies. Original tree assets were not overwritten and tree transforms/counts were preserved. The original broad decimation reduced many individual leaves to fragments. The final replacement keeps complete alpha-mapped leaf surfaces: UV-to-plane fitting extends cards across the full photographed leaf silhouette, with a curved centre segment in the nearby model. Deterministic sampling retains about 60% of the original leaf instances for the nearby version and 20% for the distant version. This increases retained leaf counts roughly twofold compared with the first realism pass (32%/9%).

Final leaf counts per shared model: island_tree_01 near 26,498; far 8,830. island_tree_02 near 17,836; far 5,901. The low-detail model uses flat two-triangle alpha cards; nearby cards use four triangles with a slight bend. Branch/trunk geometry is reduced separately. The outer tree silhouettes can vary slightly with leaf sampling, while trunks and tree placement stay fixed. This is a visual quality update, not a hardware performance certification.

## Textures and lighting

The existing Poly Haven CC0 island_tree_01 and island_tree_02 source models and their public 2K leaf diffuse/alpha/normal/roughness maps are reused. Sources: https://polyhaven.com/a/island_tree_01 and https://polyhaven.com/a/island_tree_02; licence: https://polyhaven.com/license. No account, payment or separate agreement acceptance was required. Original downloaded images are unedited.

The foliage shader is derived from the installed URP Lit and existing jungle-wind shader. Separate alpha masks use preserved mip coverage; two-sided normals avoid the solid dark back-face look. Scanned roughness, subtle vein normals, stable per-tree colour variation and restrained main-sun-dependent transmission improve leaf response. Transmission depends on the current sun/shadow lighting and does not add a glowing leaf light source. The branch material is treated as brown opaque bark, rather than green alpha-clipped foliage. Existing GPU wind parameters and deformation remain active. The existing motion-vector limitation of the wind shader still applies; no per-vertex wind motion vectors were added.

The user's approved dark jungle theme is retained. Materials, sky, sun, fog and ambient lighting were unchanged during the final density increase. Temple geometry, six towers, ground leaves, cameras, player, quest, colliders and tree placement were preserved. The initial appearance pass audited 128,295 protected components with zero changes; the final density pass audited 131,070 protected components with zero changes. The compact jungle prefab was refreshed.

## Recovery and maintenance

Before the appearance pass: workspace `Backups/TreeLeafRealism_20261102/BeforeLeafRealism.unity`. Before the final density increase: `Backups/FullerLeaves_20261102/BeforeFullerLeaves.unity`. Original mesh/material assets remain available.

Model-generation source: workspace `repair_leaf_cards.py`. Shader/setup editor sources: `Assets/Editor/RealisticTreeLeaves.cs`, `FullerTreeLeaves.cs`. The generated shader is tied to the installed URP version and should be reviewed when upgrading it. Both scene setup operations refuse duplicate installation.

Evidence: workspace `TempleStoneEvidence/TreeLeafRealismAudit.txt`, `FullerTreeLeavesAudit.txt`, `FullerLeaves_Approach.png` and `FullerLeaves_Canopy.png`. Actual Unity renders confirmed the foliage shader compiles without errors. The saved scene keeps the original quest state fresh.

Live wind verification after the density increase: game frames and controller updates advanced from 424 to 872; wind time advanced from 83.48 to 171.61. Fixed-camera canopy renders changed 174,857 of 261,250 sampled pixels, with no foliage shader errors. Evidence: `FullerLeavesWindVerification.txt` and `FullerLeaves_WindA.png` / `FullerLeaves_WindB.png` in the evidence directory. Play mode was stopped after verification and the scene retained its fresh quest state.
