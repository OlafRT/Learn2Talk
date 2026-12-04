# Learn2Talk communication system

Unity 6000.6.0f1, URP, Input System and uGUI. Every Play session or game launch starts a new run; progress is session-only.

## Scene and files

Open `Assets/Scenes/DaycareWithNPC.unity`. The scene object is named **Communication System**. Build Settings use this scene. The reusable system prefab is `Assets/Olaf Stuff/Communication/Prefabs/CommunicationSystem.prefab`.

| Folder | Purpose |
| --- | --- |
| Communication/Runtime | Dialogue, vocabulary, XP, UI and NPC reactions |
| Communication/Data | Word database, individual words, personalities, settings and facing-marker material |
| Communication/Prefabs | Reusable CommunicationSystem prefab |
| Communication/Editor | Optional vocabulary population/audit menu; excluded from game builds |
| Prototype | Replaceable capsule movement and camera scripts used for testing |

The scene uses the user's Mabook font. Keep Unity `.meta` files with their assets: they preserve references. `.asmdef` files define assembly/package boundaries. Generated Library, Temp, Logs, IDE files and builds are excluded by the existing `.gitignore`.

The old demo scene, one-off scene/UI generator and optional automated test suite were removed during cleanup. The playable system does not depend on them. VocabularyCatalogue remains as a useful content-authoring tool.

## Play and interaction

WASD/arrows move relative to the camera using the physics controller. Space jumps; a second Space press in the air performs a fart jump after learning Fart. Hold right-click and move the mouse to orbit; the cursor stays visible and unlocked. Orbit pauses over clickable UI. Click and hold an NPC's overhead orb, drag to a wheel category, and release. During the player's turn the camera pauses and the cursor remains free. The wheel opens at the initial cursor position, closes after each pick, and the NPC orb returns for the next word. A tap without dragging, an empty category, or a centre/outside release consumes no word. Escape cancels an active conversation.

The first hold starts a shared 10-second timer. It continues between picks. Chosen words appear above bottom word orbs, using one shared font size and single-line cells. Long words receive more space; an overcrowded row shrinks uniformly. All slots filled or time expired submits the sentence.

Player movement/look is paused only during PlayerTurn. NPC replies/results allow movement. A result closes automatically after the configured delay. The score stays internal; submitted sentences award score-dependent XP. Empty submissions and cancellation before submission award no XP.

## Progression and words

The purple bottom XP bar shows level progress. Defaults: one starting slot, 15 XP per level, one new slot per level, maximum nine slots. New slots apply to the next sentence. Default reward is round(score / 100 * 10). Settings live in `Data/ConversationSettings.asset`.

The database contains 346 word/category entries, including all 66 category entries from the supplied spreadsheet image. New games start with five nouns: dog, mom, dad, car and moon. The complete categorized catalogue is in WordList.md. Vocabulary, XP and story state only live in memory during the current run. Previous PlayerPrefs saves are ignored, and no new progress is written. Each new run starts at level one with zero XP, one word orb and the five starting nouns. PlayerVocabulary.ResetProgress() and its Play Mode context menu remain available for resetting progress within the current run.

Create words through **Create > Learn2Talk > Word**, then add them to WordDatabase. Set category, initial availability, emotional values, Voice Clip and relevant grammar fields. Keep permanent IDs unchanged after release. Noun/verb usages such as poop and fart are separate entries.

Emotions: Kind, Mean, Scary, Greeting, Sad, Silly. Verbs support Intransitive/Transitive/Linking uses and optional accepted subjects. Pronouns have case/number; nouns have number and standalone/mass-noun support; determiners may require singular/plural nouns.

**Learn2Talk > Expand Vocabulary** idempotently adds the curated catalogue and reapplies its starting-word flags. Change that starter set in VocabularyCatalogue if deliberately altering the base vocabulary. Ordinary word authoring does not require the menu.

NPC personalities have preferences, tolerances, a vocabulary budget and a personal word pool. Mia, Max and Bo each know 24 words; the Daycare Worker knows 64. Empty pools use a capped database subset. Story-only words are excluded. Replies sample fresh words by category, weighted by personality/reaction. Kind input gets happy/kind replies, mean input gets angry/mean replies, and fear retains fleeing. Each reply teaches at most one new word for toddlers, two for the worker. New discoveries queue top-centre **New word learned: Word (Category)** notifications; already-known words do not notify.

## NPC and object setup

ConversationPartner connects an NPC to the shared controller and its personality. WorldConversationInteraction scans for nearby NPC colliders, checks visibility, and supplies the player Transform as speaker. Assign its Interaction Camera and Player Origin when replacing the prototype controller. Use only one EventSystem in a scene.

ConversationGameplayGate's array contains the movement/look scripts paused during PlayerTurn. Replace those references when replacing the prototype controls.

NpcNonverbalResponse provides capsule reactions using a CharacterController: Amused/Pleased jumps; Frightened flees; Mean turns away briefly with an angry response, then recovers. Explicit legacy Hurt events can still refuse conversation. The power-word Stunned reaction runs away from the doorway, tips over and remains fainted for ten seconds. The old NPC CapsuleCollider is disabled to avoid duplicate collision. The physical capsule is hidden behind the camera-facing NPC Artwork sprite; the old Facing Marker is disabled. Fleeing uses collision/floor-edge probes and bounded distance/time rather than a NavMesh path planner.

Refusal belongs to the individual NPC for the current play session. Reset it with `ConversationPartner.AllowConversation()` or the component's **Allow Conversation Again** context menu. Existing reaction UnityEvents can drive replacement animation/AI.

ConversationReferent makes an object or another NPC referable: assign the WordDefinition assets that name it. TableTest is bound to the table word. For scary speech, references after a preposition are preferred, then nearby matching objects; otherwise the NPC flees from the speaker. This is a word-binding heuristic, not general language understanding. Strong emotion may cause a reaction despite incomplete grammar; grammar still dominates the score.

## Validation

Before cleanup, all 30 automated checks passed. After removing optional development files, Unity compilation, scene/prefab references and a Play Mode smoke check were performed. Prior checks covered XP, learning, word coverage, hold gestures, uniform word layout, movement during replies and physical jump/flee/refusal reactions. A standalone player build has not been run.

## Overhead speech and billboard artwork

NPC replies now appear above the addressed NPC rather than in the bottom sentence HUD. The existing Mabook text follows that NPC and the interaction camera every frame, including while the NPC flees or the player moves. Text is hidden when its speaker is disabled, destroyed or outside the view. NPC Reply Offset on ConversationView adjusts its height. An outline improves contrast. The bottom player sentence, timer, XP bar and word-learning notification are unchanged.

TestNPC has NpcBillboardDisplay and an NPC Artwork child with a SpriteRenderer. Its capsule CharacterController still handles collision, jumping and fleeing; only the original capsule MeshRenderer and Facing Marker are hidden. The four images in Assets/Images are imported as single sprites, with transparency, bottom-centre pivots and 512 pixels per unit (two-unit frame height).

| Image | Displayed state |
| --- | --- |
| Person1Neutral | Resting/neutral or confused |
| Person1Happy | Friendly, pleased, amused, or jumping |
| Person1Scared | Frightened, fleeing or stunned |
| Person1Angry | Mean replies, hurt/offended or refusing conversation |

Expressions normally remain for four seconds; active fleeing/jumping overrides the timed expression, and refusal stays angry until conversation is allowed again. The artwork rotates toward the viewing camera while remaining upright by default. Keep Upright can be disabled for full camera-aligned billboarding. These are visual state images; existing nonverbal movement remains active.

For another NPC, add a SpriteRenderer child at its feet and NpcBillboardDisplay on its ConversationPartner object. Assign the renderer, camera and four sprite references. Hide an old mesh only when replacing its visual. The component does not add colliders or alter physics.

Close-range interaction correction: visibility rays ignore colliders in Player Origin's hierarchy. Previously, the third-person camera's ray hit the player's capsule first at 1.1–1.4 units, so the valid nearby NPC was incorrectly hidden. Scenery and other NPCs still block visibility. Player Origin should reference the player root, not the camera.

Manual regression checks: 1.1, 1.4, 2.0 and 2.8 units all expose the hold orb; an intervening cube blocks it, and deleting the cube restores it. Overhead reply projection matched its NPC anchor with zero pixel error before and after NPC/camera movement. Billboard alignment was 1.0, and all four requested sprites were observed switching correctly. Unity compilation and Console checks were clean. No temporary validation objects, profiles or new test folders were retained.

## Player billboard walking frames

Player now has PlayerBillboardAnimator and a Player Artwork SpriteRenderer child. PlayerIdle, PlayerWalkLeft and PlayerWalkRight are imported as transparent single sprites with matching bottom-centre pivots and 512 pixels per unit. The original capsule MeshRenderer is hidden, while the CharacterController and movement/camera setup remain in use.

The artwork faces the viewing camera, upright by default like the NPC. Actual horizontal displacement drives animation: the two walking frames alternate every 0.16 seconds while moving, and PlayerIdle returns when motion stops. Gravity/vertical settling and camera-only rotation do not animate walking. Frame Seconds, Movement Threshold and Keep Upright are adjustable on PlayerBillboardAnimator. The animator remains active when dialogue pauses the movement script, allowing it to show idle.

Play Mode verification observed both walking sprites during 2.82 units of physical movement, PlayerIdle after stopping, and billboard alignment of 1.0 after moving the camera. Compilation/Console checks were clean. No temporary validation scripts or objects were retained.


## Language stages

| Level | Newly usable categories |
| --- | --- |
| 1 | Noun |
| 2 | Verb |
| 3 | Adjective |
| 4 | Preposition |
| 5 | Pronoun |
| 6 | Interjection |
| 7 | Determiner |
| 8 | Adverb (including where and not) |
| 9 | Conjunction |

Unlocks are cumulative; later levels continue adding word slots up to nine. The wheel greys out locked categories. Each unlocked category is guaranteed a usable word: if the player knows none in that category, one basic starter is learned automatically. Learning additional words is independent of category access. Simple early utterances such as one noun, car move, big red ball and car under table receive developmental structure credit, so XP progression does not require grammar the player cannot yet use. Later levels use the existing sentence parser.

## Recorded words

Assign an AudioClip in **Voice Clip** on each WordDefinition asset. A separate noun/verb usage can share the same clip. No recordings have been supplied or generated. Missing clips are silent. Player picks queue immediately; NPC words queue in spoken order on the addressed NPC's 3D AudioSource. The reply waits for player audio, and voiced replies remain visible until playback ends. Ending/cancelling a conversation stops its speech. WordVoicePlayer is independent of the replaceable controller and billboard art.

## Remote, TV and escape

DaycareStory on Communication System owns the sequence and scene references. Each new run starts at FindingWords with the remote back in the world and the TV power word unknown.

1. Talk to Mia and Max to learn their limited vocabularies. Mentioning remote to Mia now suffices for a clue; where and level five are not required. The clue is optional if the player finds the remote independently.
2. Mia answers with a randomly chosen clue: remote hide/sleep under table. The clue uses her own known word assets.
3. Click the TV Remote sprite while nearby, with or without a clue. It attaches to Remote Hand Anchor under Player Artwork and follows the billboard while walking. Its colliders are disabled while carried. It remains carried during the current run; a new run or progress reset restores its original world pose.
4. Approach the Television while carrying the remote. A TV Interaction Orb appears above it, matching the NPC orb artwork. Click it once to turn the TV on without opening dialogue. The TV plays its assigned video and, two seconds before the end, teaches the story-only interjection Fuck, with **Word of Power learned: FUCK (Interjection)**. The orb hides after use. Ordinary NPC replies never leak this word.
5. At level six, interjections are usable. Say the learned power word Fuck anywhere in a sentence to the Daycare Worker by the door. Fuck you and sentences with extra random words still work. The worker panics and runs roughly three metres away from the door, then collapses flat. The modeled door swings open after the collapse and stays open during the unconscious period.
6. Walk through the open doorway while the worker is unconscious to reach the win screen. Movement, camera orbit and world interaction stop at the ending; resetting progress restores them. If the window expires, the worker recovers and the phrase can be tried again.

StoryInteractable handles nearby object clicks and the physical exit trigger. StoryInteractionOrb projects the TV interaction onto the existing NPC interaction canvas, respects distance and visibility, and accepts a click rather than a hold. World objects can be used during NPC speech/results; using one closes the previous conversation. TV and exit text labels have been removed. Keep the player root, clue giver, worker and word references connected when replacing the placeholder scene objects. The new toddler/adult currently reuse the available NPC artwork with different tints. This remains a test scene, with no finished daycare environment or adult artwork.

## December 1 validation

Unity 6000.6.0f1 compiled the changed runtime/editor assemblies without errors. Transient Play Mode assertions verified fresh vocabulary/slots, locked-word learning and selection rejection, level unlocks, early grammar, isolated save reload, all 66 spreadsheet entries, and 300 mean plus 300 kind replies constrained to NPC pools. All assertions passed. A generated temporary silent clip exercised queued AudioSource playback and missing-clip handling; no test clips were retained.

The full story sequence passed both controller-level checks and scene ray interactions with the remote/TV, followed by CharacterController movement through the physical exit trigger. The original clue prerequisite was subsequently removed from remote pickup. The word-of-power phrase formatted correctly, the worker recovered after ten seconds, and the door closed again. Existing player saves were preserved. Temporary profiles/objects were removed, Play Mode was stopped, and no test folder was added. A standalone player build was not run.

## Remote interaction follow-up

Reproduced both reported blockers: a visible remote rejected pickup in FindingWords, and remote alone did not trigger Mia's clue. Pickup is now independent of the clue, and a remote mention is enough for the hint. The hand anchor and held scale are adjustable on DaycareStory; connect a real hand bone when replacing the billboard prototype.

Play Mode checks passed for remote-only hints, pickup before a clue, physical hand attachment while walking, disabled carried colliders, saved carrying restoration, reset to the original world pose, TV availability with/without the remote, UI raycast delivery to the orb, TV use during an NPC turn without opening dialogue, the power-word award, post-use orb hiding, and range/occlusion filtering. The held remote and TV orb were visually inspected. All save-mutating checks used dedicated isolated validation profiles, which were removed afterwards.

The captured Console also contained an earlier IndexOutOfRangeException from ending control restoration. Restoration now keeps each affected Behaviour together with its original enabled state instead of indexing the current Inspector array. Changing that array during an ending no longer breaks restoration; this scenario passed in Play Mode. Runtime/Editor compilation passed and no new Console errors were introduced. No standalone build was run.

## Power phrase follow-up

Reproduced the reported nine-word sentence: wow, ouch, whee, ouch, hello, hey, boo, Fuck, you. The old exact-two-word condition returned Mean, did not stun the worker, and left the door closed. DaycareStory now finds the adjacent power-word/you pair anywhere in the submitted sentence. Other words no longer invalidate it. TV discovery and the addressed daycare worker are still required.

The identical nine-word submission now returned Stunned and opened the door in Play Mode. Ten follow-up checks passed: the original two-word phrase, prefix/suffix words, trailing words, TV prerequisite, wrong addressee, missing/reversed/nonadjacent phrases, door collider/renderer opening, and escape availability. Tests used a dedicated isolated save key that was removed afterwards. Compilation passed. No scene assets or user progress were changed for this fix.

## Worker panic and faint

The power phrase now enters RunningToFaint, Fainting and Fainted states. DaycareStory supplies the doorway as the panic origin, so the worker runs into the room and sideways rather than fleeing backwards through the exit. Movement retains collision and floor-edge probes. The run is bounded by 1.2 seconds or three metres, followed by a 0.4-second fall and ten seconds unconscious. These timings are adjustable on NpcNonverbalResponse.

NpcBillboardDisplay tips the existing scared artwork onto the ground plane during the fall. Fainted artwork remains flat when the camera moves. The physical CharacterController becomes short and narrow while unconscious, then restores its exact original height, radius, centre and step offset on recovery, interruption or disable. The worker cannot converse during the sequence. Ordinary frightened reactions still flee without fainting.

Play Mode verification observed a 3.04-metre run away from the doorway, the flat ground pose, open door and escape eligibility. Eight further checks passed for phase transitions, camera-independent flat pose, disable/re-enable cleanup, repetition, timed recovery, collider restoration, upright artwork restoration and ordinary object fear. The artwork was visually inspected in the current scene. Unity compiled without errors and no new Console errors appeared. Player progress was preserved; isolated validation keys were removed.

## Remote artwork and toy ball

TV Remote uses the supplied Assets/Images/Remote.png sprite (existing Remote_0 slice). Its old cube MeshRenderer is disabled, while a Remote Artwork SpriteRenderer supplies the visible pickup and held item. ItemBillboardDisplay faces the active camera and keeps the image at a consistent world height: 0.55 metres as a pickup and 0.35 metres in hand. The remote root and held scale are uniform; use the display's height settings to adjust the image size. The pickup BoxCollider matches the sprite's world footprint and remains disabled while carried.

The existing Daycarestuff/Ball uses its SphereCollider and dynamic Rigidbody with a 0.35 kg mass, no motion constraints, interpolation and continuous collision detection. ToyBall.physicMaterial supplies rolling friction and mild bounce. The original ball mesh, appearance and ConversationReferent remain intact.

CharacterRigidbodyPush on Player turns horizontal CharacterController contacts into bounded impulses on dynamic Rigidbody objects. It ignores kinematic bodies and contacts from standing on an object. Pushes are applied once per physics step, capped at a target speed of three metres per second, with rolling torque supplied by floor friction. Transfer this component alongside a replacement CharacterController to retain toy pushing; Pushable Layers can restrict which dynamic objects respond.

Play Mode verification measured 2.91 metres of pushed movement, angular speed of 8.04 radians per second and continued rolling after release. Peak measured horizontal speed during the push was 2.96 metres per second. Sprite checks confirmed the correct texture, camera alignment, intended world/held sizes, carried collider disabling and pickup ray delivery in an unobstructed view. Furniture correctly blocked obstructed pickup views. The held artwork was visually inspected in the current daycare scene. All temporary pickup profiles were removed and existing progress was preserved. Unity compilation passed with no new Console errors; no standalone build was run.

## Fresh runs (current behaviour)

Progress persistence has been removed from PlayerVocabulary and DaycareStory. Initialization only grants initiallyKnown words and starts XP at zero. Learning, leveling, pickup, TV discovery and escape state still work throughout a run. Reinitialization by UI consumers does not erase current-run progress. Ending the run and starting again resets everything. Historical save-related validation notes above describe the earlier implementation.

Unity had both scene reload and domain reload disabled for Play Mode. Scene reload is now enabled so all instance/world state resets between Play sessions; domain reload remains disabled for fast startup. The standalone game starts fresh on each launch without Editor dependencies. Old PlayerPrefs data is neither read nor overwritten.

Verified two consecutive Play sessions in DaycareWithNPC. The first started with zero XP, level one, one orb and five nouns, then reached 120 XP, learned additional words, collected the remote and learned the TV power word. No save values were written. The second started with zero XP, level one, one orb, five nouns, FindingWords, the remote in the world with its collider enabled, no power word and an idle conversation. Unity compilation passed. No standalone build was run.

## Physics jumping and Fart unlock (current player controller)

The group member's Rigidbody-based SimpleThirdPersonController remains responsible for force-driven movement, its existing movement tuning, Space input and jump impulse. Ground support is exposed for animation and ignores the player's own colliders. There is one normal ground jump and, once unlocked, one extra jump per airborne period. A third jump is rejected. Falling off a ledge cannot be used as an ordinary free air jump before the ability is learned.

FartJumpUnlock on Player listens to PlayerVocabulary changes. Knowing either the noun or verb Fart unlocks the extra jump immediately, including when its word category is still locked or when the player is already airborne. A vocabulary reset and each fresh run lock it again. The bridge lives in the Prototype assembly, which now references the Communication runtime; the movement controller itself still has no vocabulary dependency.

PlayerBillboardAnimator uses PlayerJump whenever airborne, including falling without jumping or falling while movement controls are paused. A successful extra jump displays PlayerFart for 0.3 seconds, then returns to PlayerJump until landing. Landing restores idle/walk frames. The supplied sprites retain their existing sprite names and are imported at 512 pixels per unit with bottom-centre pivots, matching the original player frames.

Player's Simple Third Person Controller has Double Jump Audio, Double Jump Sound, Double Jump Volume and Fart Pose Seconds settings. Assets/Sounds/Fart.ogg is connected to Double Jump Sound. A dedicated Double Jump Audio child AudioSource plays the effect once for an accepted extra jump; normal jumps and rejected attempts do not play it. Speech continues to use its separate source.

The old CharacterController and CharacterRigidbodyPush components are disabled, the actual CapsuleCollider and Rigidbody remain enabled, and the old capsule MeshRenderer is hidden behind the player artwork. Rigidbody contact now handles physical toy collisions. The exit trigger accepts the physics body's root and ignores the ground-check trigger, so the existing ending still works with the new controller.

Play Mode checks passed for actual Space-key input, normal jumps before learning Fart, locked extra-jump rejection, both word-category unlock paths, unlocking while falling, the fart pose and supplied OGG playback, third-jump rejection, return to jump during flight, landing/idle restoration, airborne animation while controls are disabled, progress-reset relocking, fresh-run relocking and physical exit activation. The fart pose was visually inspected. Temporary audio validation clips were not saved. Unity compiled without errors; the controller's existing unused turnSpeed warning remains. No standalone build was run.

## Bo, faster conversations, ball play and TV reveal

Bo NPC is the third toddler in DaycareWithNPC, using the existing Bo personality and its 24-word pool. Bo currently shares the available child artwork with a purple tint. The worker, Mia, Max and Bo each have NpcBallReturn connected to the scene ball and player.

Leveling now requires 15 XP per level instead of 30; the existing score-dependent reward is unchanged. Two good early noun submissions reach level two. Ordinary new-word notifications last 2.8 seconds instead of 1.8; story-only word notifications last at least 4.5 seconds.

NPC reply display defaults to four seconds instead of five. Result display no longer locks conversation interaction: the nearby orb returns during Result, and beginning another turn dismisses the previous text and stops its voice playback. Movement and world-object interactions remain available. PlayerTurn and the active NPC speaking delay still follow their existing rules.

NpcBallReturn detects an incoming ball at the NPC capsule and punts it toward the player's current position at five metres per second, with a small upward lift and rolling spin. A one-second cooldown prevents rapid repeated kicks. Distant or departing balls are ignored. Incapacitated/fainted NPCs cannot return a ball.

The TV model now has a Video Screen child and TelevisionPresentation. To add a video, import the file and assign it to **TV > Television Presentation > Video Clip**. The VideoPlayer prepares and plays it once through a 1024-by-768 RenderTexture onto the unlit screen surface, with video audio on a separate spatial source. Assets/Video/TVVideo.mp4 is assigned. It plays once and turns the TV screen and video audio off at the end. The screen transform can be adjusted when replacing the TV model.

Two seconds before the video ends, the TV grants the power word, plays Assets/Sounds/LearnWordofPower.mp3 and starts a 4.5-second PowerWordOverlay. The rest of the screen darkens while the TV frame stays visible; 28 moving light trails travel from the TV toward the player. The mask tracks the projected TV frame as the camera moves, and the word-learning popup renders above it. The effect consumes no pointer input and does not disable movement. Looking away from the TV suppresses the mask. Story reset or disabling the TV stops playback, discovery audio and the reveal. Runtime render textures and material instances are released when the TV is destroyed.

Play Mode checks verified the three toddlers, an available orb and a successful new turn during Result, movement during results, faster leveling, automatic incoming-ball return with lift and cooldown, 2.8-second notification timing, the TV screen and supplied discovery audio, non-blocking reveal startup, timed reveal completion and reset cleanup. The focused TV mask and light trails were visually inspected in the current room. VideoClip assignment and the RenderTexture/VideoPlayer wiring are ready; actual video decoding was not exercised because no video was supplied. Unity compiled without errors and no new related Console errors appeared. No standalone build was run.

## TVVideo playback and reveal timing

Assets/Video/TVVideo.mp4 is assigned to TelevisionPresentation in DaycareWithNPC. It plays once after remote activation. The story enters WatchingTelevision while playback is pending/in progress, so the TV cannot be repeatedly activated and the power word cannot be used prematurely. A preparation/decoder error returns the story to RemoteFound so the player can retry.

Reveal Before End Seconds defaults to two. The word unlock, popup, darkened-TV focus, trails and LearnWordofPower.mp3 all trigger together when playback reaches that point. The last two seconds of video continue playing, then the TV screen and video audio turn off while the discovery effect and its sound finish independently. The natural end callback provides a fallback and cannot award or replay the reveal twice. Resetting progress cancels playback and the effect.

The actual MP4 was decoded and visually inspected on the TV in Play Mode. Validation observed no early word or reveal during initial playback. The reveal fired at video time 17 seconds, approximately two seconds before the end, while the video was still playing. The word was awarded exactly once, the reveal and supplied sound started, and playback finished without looping. Compilation passed and no standalone build was run. This replaces the earlier notes about the video slot awaiting a file.

## Hinged door, win menu and TV fill

DaycareStory now uses HingedExitDoor on the supplied DaycareWalls/Door model. Its existing hinge pivot remains fixed. Local Y starts at zero and rotates to 120 at 180 degrees per second, beginning only once the worker reaches Fainted. The mesh remains visible and its collider stays enabled on a kinematic Rigidbody throughout the swing. DoorLatch remains fixed as authored. The old primitive Exit Door blocker was removed. If the unconscious window expires before escape, the door closes again.

The learned power word Fuck is sufficient when addressed to the daycare worker; the older Fuck you phrase and extra surrounding words continue to work. Doorway escape requires the worker to be fainted and the door fully open. The doorway trigger also checks OnTriggerStay so entering while the swing finishes still wins.

Win Screen Canvas replaces the old Freedom Message. It displays **You win! You successfully escaped the daycare using your words!**, with Play Again and Quit buttons. Gameplay and audio pause while it is open, and the cursor is released. Play Again restores time/audio and reloads the scene for a fresh run. Quit exits the application in a player build and stops Play Mode in the Editor. Lifecycle cleanup restores pause and cursor settings.

TV video uses FitOutside (crop-to-fill), removing letterbox/pillarbox borders while preserving the source aspect ratio. At video completion, the VideoPlayer stops and the screen switches off; video audio is stopped/muted. The word-of-power reveal and discovery sound remain independent and continue to finish normally. Requested activation is tracked separately from screen power so the story cannot automatically restart the finished video.

Play Mode verification observed the single power word triggering panic, a delayed hinge swing to local Y120, a fixed pivot and enabled door mesh/collider. A moving physics player crossed the actual doorway trigger and opened the win menu. The menu was visually inspected; invoking Play Again restored the initial five words, zero XP, closed door and normal time/audio. The Quit button stopped Editor Play Mode. The filled TV video was visually inspected, and playback completion switched off its screen and video audio while discovery audio continued. Compilation passed. Standalone application quitting was not exercised in a player build.

## Usable category unlocks

The reported level-four wheel issue came from combining level access with a requirement to know at least one word in that category. Leveling alone therefore left empty adjective and preposition pools greyed out.

Each level now unlocks exactly one category: noun at one, verb at two, adjective at three, preposition at four, pronoun at five, interjection at six, determiner at seven, adverb at eight and conjunction at nine. Interjections remain at level six so the TV power word does not require more grinding.

PlayerVocabulary ensures at least one known word per unlocked category. Preferred starters are dog, play, happy, under, you, hey, the, slowly and and respectively. A starter is only granted if that category has no known words; words heard before the level unlock count instead. New starters use the normal learning notifications. Five-noun starting vocabulary is unchanged. Story-only words are never auto-granted, and Fart remains a discovery rather than a level reward.

Transient in-memory Play Mode checks passed for all nine levels, exactly one usable category per level, eight starter notifications, level-four adjective/preposition selection, prelearned words staying locked until their level, avoiding redundant starters, no automatic power/Fart word unlocks, and unchanged scene vocabulary. Compilation passed. No test assets or persistent progress were created.
## Bo's introduction and camera collision

Bo's first completed reply is exactly **With fart jump twice** NpcIntroduction teaches the verb Fart through the existing learning flow, unlocking the player's double jump regardless of category level. The lesson is delivered once per run; cancelling before the reply leaves it pending. Subsequent conversations use Bo's normal vocabulary and reactions. There is no additional keyboard instruction in his dialogue.

The existing camera uses right-click mouse orbit, with a pitch range of -30 to 70 degrees. A sphere cast protects the camera and its near-plane corners from scenery; collision is resolved both before and after smooth following. The player's body, NPC CharacterControllers and dynamic toys do not shorten the camera distance. Walls, furniture and the kinematic door do. The Input System UI module uses the actual free cursor position for orb clicks and the hold-and-drag wheel. No Cinemachine package was added for this iteration.

Play Mode checks verified the short first reply, learning Fart, double-jump unlocking, cancellation retry and a later normal reply. Synthetic mouse movement changed yaw without the right button held. Controlled wall checks verified pull-in, recovery and protection during smooth follow, including near-plane corners. Direct pointer-event checks verified opening the wheel, selecting a word, hiding the wheel and restoring the camera. End-to-end synthetic mouse clicks were limited by Editor focus changes. Compilation passed; no standalone build was run. No temporary test objects or scripts were retained.

## Free custom cursor

GameCursor on Communication System applies Assets/Images/Cursor.png as the visible, unlocked game cursor throughout exploration, dialogue and the win menu. The image is imported as a readable, uncompressed 64-pixel cursor; its hotspot is the raised fingertip at (26, 5). Disabling the component restores the default cursor. The camera no longer locks, hides, warps or restores the pointer. Mouse orbit requires holding right-click, pauses while hovering clickable UI and stops outside the Game view or when unfocused. Existing camera collision is unchanged.

Play Mode validation raycast an off-centre NPC orb at its actual screen position, opened the wheel, dragged to select one word and restored the camera. The cursor stayed visible and unlocked before, during and after the gesture, and through showing/hiding the win menu. The texture and scene references were verified, compilation passed and the current Console had no errors. Native cursor appearance was not captured by the Game-view renderer.

## Nearby fart-jump reactions

SimpleThirdPersonController emits FartJumped only after a successful unlocked air jump. FartNearbyReaction on Player finds NPC colliders within a 3-metre sphere and invokes their existing Mean reaction: angry artwork and a brief turn away. Each affected NPC says exactly Ew for 2.5 seconds using its own overhead ambient label on NPC Interaction Canvas. Multiple NPCs can react at once. The response has a 2-second cooldown and does not start a conversation, award XP or teach words. A normal conversation reply is visually suppressed while that speaker's ambient response is visible. Incapacitated and fleeing NPCs retain their existing behaviour.

Play Mode verification exercised a real ground jump, rejected locked air jump, successful unlocked air jump and rejected third jump. Three nearby NPCs each showed Ew, Angry and TurnedAway; a distant NPC remained neutral and silent. Responses expired normally. A second fart left a fleeing Bo and a panicking worker unchanged while another nearby NPC reacted; the conversation stayed Idle. Compilation and current Console error checks passed. Test positions and unlock overrides were discarded on leaving Play Mode. No standalone build was run.

## Presentation leveling pace

ConversationSettings now requires 5 XP per level (previously 15) and gives 10 base XP per non-empty sentence plus the existing 0–10 score bonus. Every non-empty submission therefore earns at least two levels until the cap; interjections at level six are reachable within two or three submissions. Empty submissions still award no XP. The initial five-noun vocabulary and one starting slot are unchanged, and each gained level still adds a word slot and unlocks its category/starter as before. Learning the power word from the TV is still required.

Play Mode progression checks used real noun submissions through ConversationController, verifying accelerated levels, usable interjections and zero reward for an empty submission. Compilation and current Console error checks passed. Test progression was discarded on leaving Play Mode.

## Category unlock notifications

PlayerVocabulary emits CategoryUnlocked for each newly reached category in level order, including when a single XP reward gains several levels. Learning a word in a still-locked category does not announce a category unlock. Existing knowledge does not suppress the notification when its category becomes usable.

VocabularyProgressHud has a separate New Category Notification Text and CanvasGroup below the word-learning popup, coloured soft lavender (0.77, 0.66, 0.94). It displays New category unlocked: Verb (or the relevant category) with the same fade/pop treatment for 2.8 seconds per category. Category notifications queue independently from word notifications, so both can appear together. Initial nouns are not announced. Progress reset and component disable clear pending notifications.

Play Mode checks verified simultaneous independent word/category labels, multi-level unlock order, a category containing a previously learned word, no category event from word learning alone, no duplicate events on zero XP or at the cap, and reset cleanup. The lavender text and screen position were visually inspected in Game view. Compilation and current Console error checks passed. Test progress was discarded on leaving Play Mode.

## Four-conversation category flow (current pace)

The presentation progression now has explicit target levels after each non-empty sentence: 2, 4, 6, then 9. Conversation one unlocks Verb; two unlocks Adjective and Preposition; three unlocks Pronoun and Interjection; four unlocks Determiner, Adverb and Conjunction. Nouns remain available at the start. Empty submissions do not advance the sequence. Score controls XP progress within the target level, without allowing an early category skip. Word slots still follow the reached level. The target sequence is editable on ConversationSettings. This replaces the earlier unrestricted two-to-four-level XP jump per sentence.

Play Mode checks verified the 2/4/6/9 levels for both zero and perfect sentence scores, progression reset, empty-submission exclusion and the ordered category events. Four real noun submissions through ConversationController reached the intended milestones; the test NPC's nonverbal response was temporarily disabled to isolate progression from its normal temporary conversation refusal. Runtime overrides were discarded on leaving Play Mode. Compilation passed and current Console error checks were clean.

## Replies that echo the player's topic

Ordinary replies now receive the player's sentence. NpcReplyGenerator randomly selects one distinct noun from it to echo. Without nouns, it prefers a verb or adjective, then another eligible word. The echo occupies a matching category slot where a viable reply pattern exists; sparse vocabularies use the existing random fallback with one reserved echo slot. The NPC may imitate this one heard word outside its own pool, without permanently learning it. All other words still come from the NPC's limited vocabulary. Emotional mirroring cannot replace the reserved echo. Additional incidental shared words are still possible through random sampling.

Story-only words are excluded from ordinary echo candidates. Bo's introduction and story reply overrides remain authored and unchanged. Repeat-reply rerolls also receive the player's sentence.

Generator validation sampled 800 replies across the four scene NPCs and mean, kind, frightened and neutral reactions. Checks passed for noun echoing, varied replies, configured word counts, limited remaining vocabulary and preserved emotional mirroring. Additional checks covered unknown-to-NPC nouns, verb fallback and story-word exclusion. An actual Play Mode conversation also returned the player's noun in the NPC reply. Compilation passed and no current Console errors were present. No test assets were retained.

## Strongly distinct NPC personalities (current behaviour)

The three child assets previously had identical emotion preferences, and the reaction multiplier overwhelmed the small personality weight. They now have separate profiles and curated 24-word pools: Mia is strongly kind (kind 10, greeting 7); Max is strongly mean (mean 10); Bo is strongly silly (silly 10, kind 2); the worker is stern (mean 8, kind 2), retaining a 64-word pool. Mia's fear tolerance is 2, Bo's 5, Max's 7 and the worker's 9. New-word teaching caps and the player's starting vocabulary remain unchanged.

NpcPersonality exposes Personality Strength (5) and Reaction Strength (1.5). Word sampling now uses an exponential personality affinity, suppresses conflicting kind/mean words, and adds a smaller response to the player's current tone. Normal replies retain a word reflecting the player's kind/mean reaction and a word expressing the NPC's strongest personality where the pool and reply length permit. These substitutions prefer matching category slots and protect the player's echoed topic word. When frightened or hurt, distress takes priority over the usual signature and personality weighting is reduced. Each child knows scary so frightened replies have a suitable word without expanding their pools. Nonverbal reaction logic, Bo's introduction and story overrides are preserved.

A final 2,400-reply sample across all four scene NPCs and neutral, friendly, mean and frightened reactions passed topic retention, pool membership, reply length, story-word exclusion, personality/reaction anchors and random variety checks. With the same neutral table input, average emotion totals per reply were: Mia kind 10.36 / mean 0; Max mean 10.64 / kind 0; Bo silly 10.73; worker mean 8.65. Actual Play Mode replies included Mia's You love the car and Max's My dog hate stupidly. Bo still delivered exactly With fart jump twice and taught Fart. Compilation passed and the current Console had no errors. No persistent test assets or progress were retained; no standalone build was run.

## Held remote behind the player's hand

ItemBillboardDisplay now draws the held remote at sorting order -1, behind the player's artwork at 0. The hand anchor is (0.34, 0.72, 0.03) in Player Artwork local space: slightly lowered into the hand and behind its billboard plane. Opaque arm/hand pixels cover the grip while the top and outer edge remain visible. World pickup rendering stays at order 0. Play Mode close-ups verified the overlap and that the held pickup collider remains disabled. Compilation and current Console error checks passed. Temporary camera zoom and pickup state were discarded on leaving Play Mode.

## Individual NPC drawings

DaycareWithNPC now assigns MiaNeutral/Happy/Angry/Scared to Mia, MaxNeutral/Happy/Angry/Scared to Max, BoNeutral/Happy/Angry/Scared to Bo, and DaycareWorkerNeutral/Happy/Angry/Scared to the worker. All sixteen PNGs are imported as transparent single sprites at 512 pixels per unit, with full-rectangle meshes, no mipmaps and uncompressed colours. Each character's set shares a foot-aligned pivot derived from its neutral artwork, preserving expression registration. Placeholder SpriteRenderer tints have been cleared to white. The worker's existing larger scale, billboard behaviour and scared-sprite collapse remain intact.

The four neutral appearances were visually checked in the room. Play Mode checks verified all sixteen character/expression mappings and the worker's new scared artwork during a complete faint/collapse. Runtime validation overrides were discarded on leaving Play Mode. Current Console error checks were clean. No runtime code was changed for this asset update.

The Word of Power learning notification now lasts at least 8 seconds, increased from 4.5. Ordinary word popups remain at 2.8 seconds and the TV reveal effects retain their existing timing. Play Mode verification confirmed the power-word message was fully visible after five seconds and had faded after eight seconds. Compilation passed and current Console error checks were clean.

## Remote follows every player sprite

PlayerBillboardAnimator now has a Held Item Anchor and five editable hand poses under Held item hand poses: idle, walk left, walk right, jump/fall and fart jump. Each pose has a local position relative to Player Artwork and a Z rotation. The existing Remote Hand Anchor is assigned in DaycareWithNPC. The active sprite selects the anchor pose in the same LateUpdate as the artwork, and disabling the animator restores the idle grip.

ItemBillboardDisplay updates at execution order 200, after PlayerBillboardAnimator at 100. While held, the remote follows the hand anchor's rotation and billboard plane, preserving its size and drawing behind the player's hand/arm. World pickups retain their camera-facing behaviour. The fart pose places the remote behind the tucked arm, partly obscured by the body.

Play Mode checks observed actual idle, both walking frames, jump/fall and fart-jump sprite changes. Each frame used its corresponding hand pose; measured remote-centre/anchor distance and rotation error were zero. Controlled close-ups checked the raised jumping hand, both walking hands and the tucked fart pose; walking grips were tightened after inspection. Compilation and current Console error checks passed. Temporary pose overrides, camera zoom, pickup state and jump unlocks were discarded when leaving Play Mode. No new test assets or standalone build were created.

## Gradual TV darkening

PowerWordOverlay now begins a watching phase when the TV video actually starts playing. TelevisionPresentation supplies playback progress up to the existing two-seconds-before-end reveal point. A smooth fade gradually darkens the scene around the clear TV cutout; it does not draw the discovery trails during viewing. The reveal preserves the accumulated darkness, avoiding a bright flash or restarted fade, then adds the original trails and sound with the power-word unlock. Its existing final fade-out restores normal viewing after the reveal. Cancelling/resetting the TV stops and clears both phases.

Full TVVideo.mp4 Play Mode playback measured darkness 0 at startup, 0.15 at four seconds, 0.46 at eight, 0.80 at twelve, and 0.99 at sixteen. The reveal began near seventeen seconds with continuous darkness and trails; the TV switched off after playback, and the effect finished normally. A second playback visually confirmed the mid-video TV cutout, and story reset cleared the overlay. Compilation passed and current Console error checks were clean. Runtime validation overrides were discarded on leaving Play Mode.

The TV clear cutout was subsequently tightened from +/-0.61 local units to the Video Screen quad's exact +/-0.5 bounds, so the TV bezel is darkened too. Darken Playback Fraction on TelevisionPresentation is now 0.7: full darkness arrives around 12 seconds into the current clip, instead of near 17 seconds. Play Mode playback verified full darkness before the word reveal, with the TV screen alone unobscured; the tighter cutout was visually checked. Compilation passed and current Console error checks were clean.

## Voice recordings wired from Assets/Audio/VoiceLines

84 category-and-word matches are assigned to WordDefinition.voiceClip, out of 346 word entries. Matching ignores letter case and accepts the existing Conjuction-Audio folder as Conjunction. Noun/verb Fart and Poop use their separate recordings. Four unmatched noun recordings (Doggy, Kitty, Mommy and Num-Num) remain unassigned rather than substituting different displayed words. Docs/VoiceLineAudit.md lists all 262 missing recordings by category and all 84 assignments.

Asset validation confirmed all assigned clips have non-zero duration and exact category/spelling matches. Play Mode checks queued Table, Love and You through both the player and Mia's existing WordVoicePlayer components and verified playback began, advanced to You and completed. No runtime code was changed. Current Console error checks were clean; runtime test state was discarded on leaving Play Mode.

## Definitive team vocabulary replaces the expanded catalogue

The active database and WordDefinition asset folder now contain exactly 180 entries from the final team table. Fart(Toot) is represented as the two permitted alternatives Fart and Toot; duplicate Want and Silently cells are collapsed. Interjection punctuation is handled by the sentence formatter. Mommy replaces Mom, Daddy replaces Dad, Kitty replaces Cat, Buddy replaces Friend, Moo-Moo replaces Cow, Poo-poo replaces the old verb Poop, and Scared replaces Scary. Existing assets/IDs are retained where appropriate; 191 unreferenced obsolete word assets were removed after scanning scene/asset dependencies. Audio source files were preserved.

Five starting nouns are Mommy, Daddy, Dog, Ball and Teddy. Category starters now use Jump instead of removed Play. The three children retain distinct 24-word pools and the worker a 64-word pool, all restricted to the final vocabulary. Mia's remote clue uses Remote under table or Remote sleep under table. The fart-jump ambient reaction now says Yuck, which is on the final list. The Bo introduction remains unchanged.

Both Verb Fuck and Interjection Fuck are story-only. TV discovery teaches both grammatical uses with a single power-word notification; either can trigger the worker's existing panic/escape sequence afterward. Neither is included in normal NPC pools or automatic category starter grants. Learn supports an optional notification flag for silently granting the alternate usage.

72 existing matching recordings are assigned, including the newly matching Mommy and Kitty files; 108 entries need recordings. Different pronunciations are not silently substituted. Docs/WordList.md is the complete current list and Docs/VoiceLineAudit.md contains every missing recording, assignment and unused audio file. The editor menu now syncs only the definitive list, so it cannot reintroduce the old expanded vocabulary.

Validation passed for exact database/asset counts, an idempotent resync, all required entries, matching audio names, restricted NPC pools and 800 generated replies. Play Mode checked the five starting nouns, Bo's short lesson and double jump, the remote clue, all nine usable categories, both power usages staying locked until TV discovery, one power popup and the verb usage triggering worker panic. Compilation and current Console error checks passed. Runtime test progression was discarded; no standalone build was run.

## Approved additions from the remaining recordings

The vocabulary now also includes the 16 words covered by previously unused recordings: nouns Bear, Cat, Cow, Doggy, Friend, Num-Num and Toilet; verb Poop; adjectives Awful, Crunchy, Delicious, Disgusting, Fuzzy, Silent and Smelly; pronoun We. Each has its matching clip, category, grammar and emotional values. New IDs avoid collisions with existing renamed assets such as Kitty/Cat and Poo-poo/Poop, preserving their distinct references and recordings.

All 16 additions are included across the NPC pools without expanding their 24/24/24/64 limits. The five starting nouns remain unchanged; none of these additions are initially known. The catalogue's authoritative list includes them, so resync preserves them. Docs/WordList.md and Docs/VoiceLineAudit.md now report 196 entries, all 88 recordings in use, and 108 entries still needing audio.

Validation confirmed unique IDs, all 16 clip assignments, no unused recordings, unchanged starting vocabulary, valid NPC pools and an idempotent resync. 640 generated replies retained the topic and valid database membership. Compilation and current Console error checks passed. No runtime code was changed.

## Dialogue wheel button sounds

ConversationView plays Assets/Audio/SoundEffects/UIButton2.mp3 when a valid hold opens the wheel, and UIButton1.mp3 only after a word is accepted. Cancelled gestures, centre releases and locked categories do not play the selection sound. A dedicated 2D Dialogue Wheel Audio source under Communication System continues playing when the wheel object closes and does not interrupt word voices. Wheel Sound Volume is adjustable on ConversationView (default 0.8).

Play Mode pointer-event checks verified opening audio, successful selection audio surviving wheel closure, and silence for cancelled/locked selections. Compilation and current Console error checks passed. Test progress was discarded on leaving Play Mode.

## TV range, remote button audio and hover cursor

TV / StoryInteractable now has a 5-metre Use Distance (previously 3). Successful activation plays Assets/Audio/SoundEffects/Button_Press.wav once through the dedicated 2D Remote Button Audio source. Use Sound Volume is adjustable on that StoryInteractable, default 0.8. Failed/out-of-range/repeated uses do not play it. Video and discovery audio remain on their separate sources. The TV Interaction Orb's missing target reference was reconnected to TV.

GameCursor on Communication System switches between Cursor and CursorSelect while hovering usable world story objects, visible NPC/TV interaction orbs, available wheel categories and enabled UI buttons. It uses UI raycasts first, then the same range, visibility and story availability checks as world interaction. It does not show the selection cursor for locked wheel categories, busy NPCs, a TV without the remote, a used TV or out-of-range objects. The pointer remains visible and unlocked. CursorSelect is a readable, uncompressed 64-pixel cursor with the same fingertip hotspot (26,5). World clicks and hover queries both resolve child colliders to their parent StoryInteractable.

Play Mode checks verified remote hover/pickup, the TV model and repaired orb becoming available after pickup, availability and sound at 4.41 metres, rejection at six metres, no repeated sound, busy-NPC hover suppression, and available/locked/centre wheel hover states. Background and out-of-view coordinates do not select. The native OS cursor texture itself was verified by asset assignment/import settings; programmatic hover checks exercised the shared queries independently of Editor focus. Runtime test positions, interaction progress and temporary overrides were discarded on leaving Play Mode. Compilation passed and current Console error checks were clean.

## Seven-word sentence cap

ConversationSettings.maximumWordSlots is now 7. Maximum language level is separately fixed at 9 so all nine category unlocks and the 2/4/6/9 presentation milestones remain available. Word capacity progresses 1 -> 2 -> 4 -> 6 -> 7 with those milestones. Play Mode checks verified max level nine, all nine usable categories, seven visible orbs, automatic submission after the seventh word and rejection of an eighth selection. Compilation and current Console error checks passed; runtime test progress was discarded on leaving Play Mode.

## Remaining voice lines and normal jump sound

All 196 word entries now have recordings: 108 new assignments plus the 88 existing assignments. Category and spelling matching ignores case and display punctuation; KABOOOOM explicitly uses Interjection-Audio/Kabooom.mp3. Docs/VoiceLineAudit.md now reports complete coverage with no missing words.

Player / SimpleThirdPersonController has a Normal Jump Sound section with Jump Audio, Jump Sound and Jump Volume (default 0.8). JumpSound.mp3 is assigned to a dedicated child Jump Audio source. Only an accepted grounded jump plays it. The existing double-jump branch retains its Fart sound, pose and event. Footstep and word-voice sources are unchanged.

Play Mode verified a grounded jump played JumpSound without fart audio, a locked air-jump attempt was silent, a learned Fart double jump played fart audio without JumpSound, and a rejected third jump was silent. A sequence of three newly voiced words played through the existing word speaker and completed. All 196 clip references matched their categories/spelling (including the documented alias), had non-zero duration and passed validation. Compilation and current Console error checks passed; temporary learning/test state was discarded on leaving Play Mode.

## Shared word-voice gain

ConversationSettings / Word voices / Voice Gain Decibels is the shared control for the player and all four NPC word speakers. Default is +8 dB (about 2.5x signal amplitude), adjustable from -12 to +12 dB. WordVoicePlayer applies gain through PlayOneShot when each queued word begins. Its busy/queue/stop behaviour remains intact, and components without settings retain unity gain. Original recordings and sound-effect volumes are unchanged.

All scene word speakers reference the shared ConversationSettings asset. NPC voice AudioSources retain directional 3D positioning but now use Min Distance 8, avoiding attenuation within normal camera-to-speaker conversation distance. Beyond that radius they still fade toward the existing 20-unit maximum. The player voice remains 2D.

Read-only analysis of all 196 recordings found a maximum sample peak of 0.371; the +8 dB default brings that to approximately 0.933 for a solo recording. Play Mode checked amplified output, sequential NPC word playback, natural completion and StopSpeech cleanup. Compilation and current Console error checks passed. Temporary audio-test objects and runtime state were discarded; no audio files were rewritten.
## Reliable Remote introduction

MiaNPC now uses the existing NpcIntroduction component to say "You want remote" on her first completed conversation and teach the Noun Remote. After that she returns to normal replies; saying Remote to her triggers the existing location clue. ProgressReset makes the introduction available again.

Previously Remote depended on random replies, but noun echoing reserved the only noun slot in Mia's available 2-4-word patterns, preventing a new noun while responding to a player's noun. This story-critical word now has a guaranteed introduction without changing ordinary echoing or NPC vocabulary sizes.

Play Mode verified Remote was unknown initially, learned on Mia's first reply, and the introduction was consumed. A subsequent sentence containing Remote produced the existing location clue. ResetProgress removed Remote and restored the introduction. Runtime test progress was discarded on leaving Play Mode.
## TV interaction and power-word audio correction

Removed the explicit player WordVoicePlayer.PlayWord call from CompleteTelevisionVideo. Learning the power word still grants both grammatical forms and shows the discovery presentation, but does not speak its vocabulary recording. Normal dialogue voice playback, the video's own audio and the discovery sound remain separate.

Removed the TV Interaction Orb UI object from DaycareWithNPC. The TV remains directly clickable through WorldConversationInteraction, with the existing range/remote requirements, hover cursor and remote-button sound.

Before the fix, invoking CompleteTelevisionVideo queued player speech. After the fix, Play Mode verified it learned the word without queuing speech, while explicit spoken-word playback still queued normally. A ray aimed at the TV passed hover and direct-click checks and activated WatchingTelevision with no remaining story-orb objects. Script compilation and current Console error/warning checks passed. Temporary runtime positions and progress were discarded on leaving Play Mode.
## Escape pause menu

Pause Menu Canvas / PauseMenu provides Escape-to-toggle, Resume Game and Quit, using the existing win-screen artwork and button styling. Its full-screen panel blocks clicks into gameplay. Escape no longer cancels conversations. Opening cancels an in-progress wheel drag without submitting a word; the conversation itself is preserved. Gameplay time and AudioListener are paused, and previously playing configured VideoPlayers are paused/resumed, including videos that start after preparation while the menu is open. Popup/XP animation, word-voice queues and discovery-effect updates now respect zero time scale. Resume restores the prior time scale, audio-pause state and UI selection. Quit stops Play Mode in the Editor and exits the application in builds. The win screen prevents opening another pause layer.

Unity compilation passed. Play Mode verified the two-button layout visually, a conversation timer remaining at 10 seconds across pause, Resume restoring gameplay/audio, win-screen exclusion and Quit exiting Play Mode with time/audio state restored. The TV was prepared but did not advance in this Editor test, so actual advancing-video pause/resume remains a manual check. No standalone application quit was run.
