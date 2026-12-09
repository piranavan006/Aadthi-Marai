Aadhi Marai - Ancient King Guardian

TRY IT
1. In Unity choose Aadthi Marai > Guardian AI > Start local Guardian AI.
2. Choose Aadthi Marai > Guardian AI > Play isolated Guardian lab.
3. Type a question or select Next step, Clue hint or Healing. In the lab,
   Previous/Next stage lets you inspect all eleven progress stages.
4. End Conversation or Escape resumes movement. Stand near the Guardian
   and press F to speak again. WASD and mouse move the lab traveller.
5. Stop Play to return to editing. The original Play startup scene is restored.

TEMPLE GAME
GuardianSettings.installInTemple enables a runtime Guardian near the first
temple gate. It uses the actual mission, mural and clue flags. Conversation
pauses gameplay and restores the previous hero, camera, cursor and time state.
The normal game scene asset is not rebuilt or replaced.

LOCAL MODEL
This laptop's CPU-only Ollama installation and verified llama3.2:3b model are
in D:\AadthiGuardianAI, outside the Unity project. A model server runs only on
127.0.0.1:11434. No cloud API, account, Python or paid service is used.
The Start local Guardian AI menu runs Tools/Start-GuardianAI.ps1 hidden.
For another installation location run that script with -InstallRoot.
For another PC install Ollama and llama3.2:3b separately; models are not bundled
with the game build. Ollama must be running for generated responses.

CPU inference keeps the game's graphics memory available. The model remains
loaded for two minutes after use, then Ollama may release it. The test-lab
status explicitly distinguishes generated answers from local record fallback.
If the model is unavailable, times out, fails source checks, or produces an
invalid response, the retrieved English/Tamil game records are shown.
Llama 3.2 3B was not reliably fluent in Tamil during testing. Tamil questions
therefore use the verified Tamil RAG records immediately by default, labelled
Temple records. English questions use the local model. Only enable the
generateTamilWithModel setting after testing a more capable Tamil model.

EDIT KNOWLEDGE
Assets/Resources/GuardianAI/Knowledge_Base contains eight editable JSON files:
GameStory, KingHistory, PuzzleHints, TempleInfo, KeyPieces, GameControls,
GameRules and GuardianRules. No model retraining is needed to change them.
Each entry has a unique id, English and Tamil content, keywords, minStage,
optional maxStage (-1 means no expiry), and optional protectedTerms.
Run Aadthi Marai > Guardian AI > Run knowledge and spoiler checks after edits.
Do not put future answers in earlier-stage records. Only the first chapter's
implemented locations are described; later key locations are not invented.

GROUNDING AND LIMITS
Keyword retrieval filters records by a snapshot of trusted progress before
scoring. Only allowed records enter the generation prompt. Future protected
subjects are answered locally with a current-stage hint. Generated answers
must cite retrieved IDs and pass the sealed-term/language/length checks.
This is a compact local keyword RAG prototype, not a semantic vector index.
The checks reduce mistakes; they do not prove that every possible generated
sentence is factually entailed. Keep knowledge precise and test new content.

VERIFICATION ON THIS LAPTOP
84 knowledge/progress/spoiler checks passed across 31 bilingual records.
Isolated Play tests passed F, Escape, repeated open/close, late-reply
cancellation, unknown-topic refusal, sealed questions and Tamil fallback.
Actual Unity-to-Ollama English generation passed at about 5-6 s. Tamil uses
immediate verified records by default after a poor Tamil generation test.
Lab rendering continued while waiting (152-258 fps in this simple paused scene;
not a full-game benchmark). The temple integration also passed real F/Escape,
live progress, hero/camera restoration, no double Pause and unchanged save.
The full temple rendered about 20 fps while the conversation waited for AI.
CPU model working memory was about 2.3 GB. Timing and FPS depend on hardware,
scene complexity and whether the model is already loaded.

ROLLBACK
Disable installInTemple on Resources/GuardianAI/GuardianSettings to remove the
runtime NPC from future temple sessions. The only existing gameplay source
changes are an Escape guard in AadthiGameSettings, preventing one keypress from
closing the Guardian and opening Pause on the same frame, and conversation-only
visibility guards on the quest and medkit HUD so they cannot cover the panel.
