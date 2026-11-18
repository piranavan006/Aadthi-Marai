> Historical visual-design report. The navigation described below is superseded by ONBOARDING_REPORT.md: Account → Name → DOB/Age → Main Menu → direct PLAY.

# AADTHI MARAI — Reference UI completion

Completed in the connected Unity project:
D:/game unicom/newwww/ui
Unity: 6000.0.84f1
Scene: Assets/AadthiMaraiRoyalUI/Scenes/RoyalManuscriptUI.unity

## Design implemented

The latest supplied four-screen jungle-temple reference was used as the visual direction:
- Moonlit jungle, explorer campsite, waterfall, lantern, maps, and torch-lit temple entrance.
- Golden Tamil title artwork and separate editable THE HIDDEN LEGACY subtitle.
- Ornate gold-bordered dark buttons, crimson primary actions, and separate menu icons.
- Curled parchment panels with faded temple/map details.
- Thin gold screen frame and localized three-step navigation indicator.
- Larger bold functional typography throughout; Home menu labels are 36 pt instead of the earlier 22 pt.
- Real bold rendering in the Windows Indic shaping supplement, so Tamil and Sinhala also render bold.
- Separate editable Unity Images, TMP labels, inputs, dropdowns, sliders, panels and reusable prefabs.

The artwork is a reference-derived recreation, not a pixel-identical extraction of the collage. Background, title, parchment and button artwork were created separately and imported as transparent sprites where applicable. The collage is not used as a flattened interactive interface.

The existing local-only game flow remains:
Home → Player Profile → Character Selection → How to Play → Start Game.
Home also opens How to Play, Settings and Exit.
Nickname, age and local Player ID remain supported. No Gmail service, government-ID check or online login was added from the illustrative reference.

## Resumed work

The previous disconnect happened after the reference scene had been saved and an initial 29-check test run passed. The saved artwork, larger bold fonts, button styling and parchment spacing were retained.

On reconnection:
- Confirmed the correct ui project and saved scene.
- Cleaned the interrupted Castro_Test profile. Restored the nickname/age visible before the interrupted test. Cleared the test character choice.
- The exact old audio preference snapshot had been held only in the interrupted execution session; the test audio values were reset to UI defaults (Master 80%, Music 65%, Effects 80%). Current language selection was retained.
- Added durable preference snapshots and automatic restoration to the editor-only test runner, including restoration when the test component is destroyed.
- Fixed Exit dialog spacing and prevented two parchment panels appearing behind that dialog.
- Refined profile footnote width so Tamil/Sinhala text clears the decorative quill.
- Refined card borders and simplified instruction-row decoration to keep labels unobstructed.
- Saved the scene and root prefab again.

## Verification

29/29 frame-paced Play Mode interaction checks passed after reconnecting and reloading the scene:
- EventSystem raycast clicks and navigation.
- Nickname and age validation.
- Profile persistence and Player ID.
- Male/Female placeholder selection and selection border.
- Character confirmation and Guide navigation.
- All nine scrollable control entries and mouse-wheel scrolling.
- Explicit missing-gameplay HUD preview.
- In-game/HUD language switching.
- Home → Guide → Back and Settings → Back.
- Slider track pointer input and settings persistence.
- Exit confirmation and cancellation.
- Opening the language dropdown and selecting its actual Tamil item.
- Immediate Tamil/Sinhala text changes.
- Font-atlas coverage.
- Zero missing scripts, one EventSystem and hover animation.
- The new test run restored preferences and left no Castro_Test nickname saved.

Layout checks passed at 1920×1080 and 1280×720:
Home buttons, logo, subtitle, profile inputs, Continue/Confirm buttons, Settings Back and HUD remain inside the screen. Visible functional TMP labels are bold.

Visually inspected English, Tamil and Sinhala profile screens, Home, character selection, How to Play and Settings. The profile input padding and multilingual footnote were checked after refinement.

Final Console checks returned zero errors. A temporary MCP ping delay during Play Mode entry recovered successfully.

Native end-of-frame ScreenCapture was used for evidence to avoid the previously observed Unity MCP ScreenshotUtility recursion issue.

## Main screenshots and logs

All are under Assets/AadthiMaraiRoyalUI/Verification/Reference/:
- Home1920Final.png
- Home1280Final.png
- ProfileTamilFinal.png
- ProfileSinhalaFinal.png
- ProfileEnglish.png (earlier English capture before the final small spacing refinements)
- CharactersFinal.png
- GuideFinal.png
- SettingsFinal.png
- FunctionalChecks.txt
- LayoutChecks.txt
- PreferenceSnapshot.txt

Earlier captures are retained as development evidence. Some were taken before the final small visual refinements.

## Changed and created files

Paths relative to D:/game unicom/newwww/ui/:

Modified:
- Assets/AadthiMaraiRoyalUI/Scenes/RoyalManuscriptUI.unity
- Assets/AadthiMaraiRoyalUI/Prefabs/RoyalUIRoot.prefab
- Assets/AadthiMaraiRoyalUI/Prefabs/RoyalButton.prefab
- Assets/AadthiMaraiRoyalUI/Scripts/RoyalUI.cs
- Assets/AadthiMaraiRoyalUI/Scripts/RoyalIndicText.cs
- Assets/AadthiMaraiRoyalUI/Scripts/RoyalUIPlayChecks.cs
- Assets/AadthiMaraiRoyalUI/IMPLEMENTATION.md (latest-report pointer)

Created:
- Assets/AadthiMaraiRoyalUI/Scripts/ReferenceUIStyle.cs
- Assets/AadthiMaraiRoyalUI/Scripts/Editor/RoyalReferenceRedesign.cs
- Assets/AadthiMaraiRoyalUI/Art/Reference/Background.png
- Assets/AadthiMaraiRoyalUI/Art/Reference/Logo.png
- Assets/AadthiMaraiRoyalUI/Art/Reference/Panel.png
- Assets/AadthiMaraiRoyalUI/Art/Reference/Button.png
- Assets/AadthiMaraiRoyalUI/Art/Reference/CrimsonButtonInset.png
- Assets/AadthiMaraiRoyalUI/Art/Reference/FrameCorner.png
- Assets/AadthiMaraiRoyalUI/Art/Reference/MenuIcon0.png through MenuIcon3.png
- Assets/AadthiMaraiRoyalUI/Verification/Reference/
- Assets/AadthiMaraiRoyalUI/REFERENCE_UI_REPORT.md

Unity-generated .meta files are included.

## Backups

Before typography:
Assets/AadthiMaraiRoyalUI/Backups/Typography_20261117_113621/

Before the reference redesign:
D:/game unicom/newwww/ui/RoyalUIBackups/BeforeReferenceMatch_20261117_114640.zip

Before reconnect cleanup/final polish:
Assets/AadthiMaraiRoyalUI/Backups/Resume_20261118_035241/

The previous quiet temple assets and original scenes remain preserved. The former 3D menu background is inactive. No hero model, rig, animation, controller or asset in the separate AADTHI_MARAI gameplay project was changed.

## Remaining integration limits

This completes the UI implementation and verification supported by the connected UI project. Both explorer prefabs, real gameplay level/controller, character portraits and audio tracks are still absent. Character cards explicitly show placeholders; Start Game opens an honest HUD preview until gameplay integration is supplied.

No executable build, real gameplay spawn or cross-platform Indic shaping was tested. The existing Indic shaping helper currently targets Windows. Generated title artwork is reference-derived and has not been designated as an official final logo.

