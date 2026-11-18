> PLAY navigation has been updated: Main Menu → PLAY → CONTINUE / NEW GAME / BACK. See PLAY_MENU_REPORT.md for current behavior and verification. The direct-PLAY description below is historical.

# AADTHI MARAI — Account-first UI implementation

Updated 18 November 2026 in the connected Unity Editor.

Project: D:/game unicom/newwww/ui
Unity: 6000.0.84f1
Scene to open: Assets/AadthiMaraiRoyalUI/Scenes/RoyalManuscriptUI.unity

## Result

The reference-style moonlit jungle/temple background, golden Tamil title, THE HIDDEN LEGACY subtitle, curled parchment, dark gold-bordered buttons, crimson primary actions, larger bold text, and editable UI layers were retained.

The first-run flow is now:

Account choice → Name → Date of birth / Age → Main Menu.

The account page offers Continue with Google, Continue with Facebook, and Continue as Guest. Guest works offline and requires no email/password. Once setup is complete, the menu shows PLAY, HOW TO PLAY, SETTINGS and EXIT. A returning completed Guest opens that menu directly.

The separate Name page asks exactly:
"King Cholan wants to know your name"

The separate Age page asks exactly:
"King Cholan wants to know your age"

Age is selected using Day / Month / Year dropdowns. Month names follow the selected language, month lengths and leap years are respected, and the calculated age is shown. A valid birth date giving an age from 1 to 120 is required. This is profile information, not verified age.

PLAY now directly loads the configured adventure scene. It no longer routes through Profile, Character Selection or How to Play. The destination scene remains responsible for its hero/controller/spawn point. No hero animation or controller is changed.

## Working functionality

- Account-first startup and a guard preventing Home before required profile setup.
- Offline Guest identity, local AM- player ID and per-account local profiles.
- Name validation (2–24 characters, letters/numbers, spaces, underscores, hyphens and Indic combining characters).
- Name error clears when the player edits the input.
- Separate DOB page with validation, automatic age calculation and Back.
- Persistent completion state; resuming a partly completed Guest opens the remaining setup step.
- Completed returning Guests skip setup.
- Settings → Change Account returns to account choice without deleting saved Guest profile data.
- Home → How to Play → Back, Settings → Back, and Exit confirmation/cancel.
- English / Tamil / Sinhala switching on Account, Name, Age, Settings and gameplay HUD.
- Saved language, Master / Music / Effects settings and local profile data.
- Windows Indic shaping for bold Tamil and Sinhala. TMP fallback submeshes are hidden along with the Latin mesh while the shaped text is shown, preventing duplicate glyph rendering in input fields.
- Direct asynchronous scene loading, blocking loading overlay and menu/HUD handoff.
- The menu EventSystem is disabled before loading and re-enabled only if the destination has no active EventSystem.
- Original character preview panels and their missing-prefab warnings remain preserved, but the new PLAY path does not visit them.

## Social login status — integration required

Google and Facebook are integration points, not working production login in this project yet.

Installed the official com.unity.services.authentication package (3.9.0), with a RoyalSocialAuth bridge that calls:
- AuthenticationService.Instance.SignInWithGoogleAsync(googleIdToken)
- AuthenticationService.Instance.SignInWithFacebookAsync(facebookAccessToken)

RoyalSocialTokenSource defines the platform SDK adapter for token acquisition, optional restore, cancellation and sign-out. Neither platform SDK/token-source component nor its developer app/provider configuration was present in the inspected project. The source slots are therefore intentionally empty.

Pressing either social button shows a localized message explaining that the provider is unavailable in this build and offers Guest. The UI does not treat a button click or saved provider name as successful authentication. Only a verified Unity Authentication session can create a social profile.

See SOCIAL_LOGIN_SETUP.md for the remaining configuration. Real Google/Facebook sign-in, account recovery, provider cancellation and provider session restoration could not be tested against live accounts.

Guest and profile/settings data remain local; cloud save/sync has not been added.

## Gameplay integration status

RoyalUI.gameplayScene is still empty because no actual adventure level exists in the connected UI project. The retained SampleScene is an original empty template, not the game.

Until the actual adventure scene is imported/available and assigned, PLAY stays on Home and displays:
"The adventure level is not available yet."

The direct loader was exercised successfully against an explicitly named isolated QA scene:
Verification/Onboarding/RoyalOnboardingLoadTarget_QA.unity

That scene is not gameplay and is not in the final build scene list. The test temporarily enabled it, verified actual LoadSceneAsync + HUD + EventSystem handoff, and restored the original build list. No QA destination is assigned in the saved UI scene.

To connect the real level: add it to Build Profiles' scene list and assign its name/path to RoyalUI.gameplayScene on the Royal UI root. Character selection is no longer a prerequisite. Keep the existing player/controller in the destination scene.

## Verification

68/68 frame-paced Play Mode checks passed after the final input-rendering and EventSystem fixes.

The runner uses actual EventSystem raycasts/pointer clicks for the main buttons. It checks:
- First-run Account page and Home guard.
- Both unconfigured social-provider messages; no false authenticated identity.
- Guest → Name → Age → Main Menu.
- Exact English questions and invalid name/date validation.
- Leap-year and non-leap-year day handling.
- Custom names, Indic names, DOB, age, player ID and profile persistence.
- Immediate localization and native Indic input visibility without duplicate TMP meshes.
- Returning Guest skip and Change Account behavior.
- How to Play, nine control rows, Settings, audio persistence, Exit and hover effects.
- All new translation glyphs covered by the TMP fallback atlas.
- No missing scripts and one active EventSystem.
- Active controls within the viewport at 1920×1080 and 1280×720.
- Actual direct scene loading to the QA target, loading overlay closure, HUD display and EventSystem handoff.
- Tamil/Sinhala changes in the loaded HUD.

Visually inspected the Account, Name and Age pages, Tamil Name, Sinhala Age, and 1280×720 Home. The final Tamil input capture shows a single correctly shaped layer. Additional native screenshots cover English/Tamil/Sinhala setup, Home, Settings, Guide and 720p layouts.

Final Console query returned zero errors and zero warnings.
Original preference values were restored after tests (including existing nickname, age, player ID, language and volumes); test per-account keys were removed. The original enabled scene list was restored.

Evidence:
- Verification/Onboarding/OnboardingChecks.txt
- Verification/Onboarding/Account1920.png
- Verification/Onboarding/Name1920.png
- Verification/Onboarding/Age1920.png
- Verification/Onboarding/NameTamil1920.png
- Verification/Onboarding/NameSinhala1920.png
- Verification/Onboarding/AgeTamil1920.png
- Verification/Onboarding/AgeSinhala1920.png
- Verification/Onboarding/AccountTamil1920.png
- Verification/Onboarding/AccountSinhala1920.png
- Verification/Onboarding/Home1920.png
- Verification/Onboarding/Home1280.png
- Verification/Onboarding/Profile1280.png
- Verification/Onboarding/AgeSetup1280.png
- Verification/Onboarding/Settings1920.png
- Verification/Onboarding/Guide1920.png
- Verification/Onboarding/QA_DirectLoadHUD.png (QA evidence only)
- Verification/Onboarding/PreferenceSnapshot.json (durable recovery snapshot)

## Changed and created files

All paths below are relative to D:/game unicom/newwww/ui/.

Modified:
- Assets/AadthiMaraiRoyalUI/Scenes/RoyalManuscriptUI.unity
- Assets/AadthiMaraiRoyalUI/Prefabs/RoyalUIRoot.prefab
- Assets/AadthiMaraiRoyalUI/Scripts/RoyalUI.cs
- Assets/AadthiMaraiRoyalUI/Scripts/ReferenceUIStyle.cs
- Assets/AadthiMaraiRoyalUI/Scripts/RoyalIndicText.cs
- Assets/AadthiMaraiRoyalUI/Scripts/RoyalUIPlayChecks.cs (legacy checks guarded; superseded by onboarding checks)
- Assets/AadthiMaraiRoyalUI/IMPLEMENTATION.md
- Assets/AadthiMaraiRoyalUI/REFERENCE_UI_REPORT.md (historical flow warning)
- Packages/manifest.json
- Packages/packages-lock.json

Created:
- Assets/AadthiMaraiRoyalUI/Scripts/RoyalAccountFlow.cs
- Assets/AadthiMaraiRoyalUI/Scripts/RoyalSocialAuth.cs
- Assets/AadthiMaraiRoyalUI/Scripts/RoyalSocialTokenSource.cs
- Assets/AadthiMaraiRoyalUI/Scripts/RoyalOnboardingPlayChecks.cs (Editor only)
- Assets/AadthiMaraiRoyalUI/Scripts/Editor/RoyalOnboardingBuilder.cs
- Assets/AadthiMaraiRoyalUI/ONBOARDING_REPORT.md
- Assets/AadthiMaraiRoyalUI/SOCIAL_LOGIN_SETUP.md
- Assets/AadthiMaraiRoyalUI/Verification/Onboarding/ (captures, checks, recovery snapshots and QA target)
- Assets/AadthiMaraiRoyalUI/Backups/BeforeOnboardingPackages/

Unity-generated .meta files accompany imported assets/scripts.

## Backups and preservation

Before onboarding:
D:/game unicom/newwww/ui/RoyalUIBackups/BeforeAccountOnboarding_20261118_042158.zip

Before adding Authentication:
Assets/AadthiMaraiRoyalUI/Backups/BeforeOnboardingPackages/manifest.json.backup
Assets/AadthiMaraiRoyalUI/Backups/BeforeOnboardingPackages/packages-lock.json.backup

No original scene was deleted. Existing artwork was reused; no art replacement was performed in this onboarding change. Character models/rigs/animations/controllers and the separate AADTHI_MARAI gameplay project were not modified.

The saved editor scene starts with Account visible and no test profile pre-completed. Play Mode is stopped after verification.

## Artwork and unverified work

The reused reference-derived background, Tamil title, parchment and button sprites remain temporary reference artwork, not approved official game branding or historically certified illustrations. Simple G/f text marks are temporary provider indicators, not official logo assets. Character portraits/previews, playable character prefabs and audio tracks remain missing. Functional controls remain separate editable Unity objects; the collage is not used as a flattened interface.

Not verified: real adventure gameplay/spawning/animations, live social-provider login, a standalone build/actual application exit, non-Windows complex-script rendering, and a native-speaker review of every translated phrase. The current shaping supplement uses Windows Nirmala UI; other target platforms need a suitable shaping implementation before shipping.

