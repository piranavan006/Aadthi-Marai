# Tree trapping repair — 2026-11-16

Project: JungleFreshStart. Scene: Assets/Scenes/JungleSanctuary_Temple.unity.

Reported tree: TwistedTree1039 at (-291.186859, 1.109491, 74.519066), Dreadwood wilderness. The bark used a one-sided non-convex collision shell with intersecting root surfaces. Directional tests reproduced inability to retreat. The forest bark reduction also contained open and non-manifold edges.

Saved changes:
- Fitted closed core segments on 3,206 jungle trunks; retained original bark/root geometry.
- Replaced the open collision on 833 twisted trees with individually closed convex roots, short stem sections and branches. Preserved the obsolete collider components disabled for inspection/Undo.
- 5,831 closed root pieces and 13,139 closed body pieces preserve individual roots and spaces between them.
- Tree-only AadthiTreeRecovery on the existing player resolves real overlap against marked closed wood volumes. It restores a recent clear point where appropriate and otherwise resolves outward. It does not make foliage solid.
- Controller skin width .025 local units, zero minimum move distance, overlap recovery enabled. Existing movement, camera, katana, door, jump and slide scripts unchanged by this tree repair.
- Backup: TreeTrapRepair/Backup/BeforeTreeRepair.unity.

Verification in advancing Play mode:
- 48 approach/retreat cases passed: 3 representative tree families, 8 directions, standing and slide-height capsules.
- 3 embedded-start recovery cases passed.
- Actual W+Shift at the reported tree stopped at the wood; S+Shift retreated 4.36m.
- Actual embedded-point recovery triggered, then W+Shift moved 3.93m clear.
- Final nearby gameplay camera distance: 4.04m. The saved spawn was restored by leaving Play mode.
- Current Unity console: zero errors. Existing 14 terrain-neighbor warnings remain.

The automated geometry checks cover representative instances, not every individual tree placement. Test helpers and JSON results are in this directory. Generated collision assets and runtime components are under Assets/JungleEnvironment/CollisionRules/ClosedTrunks.
