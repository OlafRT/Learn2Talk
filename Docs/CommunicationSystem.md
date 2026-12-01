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

WASD/arrows move relative to the camera. Hold right mouse to orbit. Approach TestNPC and hold its overhead orb, drag to a wheel category, and release. The wheel opens at the initial cursor position, closes after each pick, and the NPC orb returns for the next word. A tap without dragging, an empty category, or a centre/outside release consumes no word. Escape cancels.

The first hold starts a shared 10-second timer. It continues between picks. Chosen words appear above bottom word orbs, using one shared font size and single-line cells. Long words receive more space; an overcrowded row shrinks uniformly. All slots filled or time expired submits the sentence.

Player movement/look is paused only during PlayerTurn. NPC replies/results allow movement. A result closes automatically after the configured delay. The score stays internal; submitted sentences award score-dependent XP. Empty submissions and cancellation before submission award no XP.

## Progression and words

The purple bottom XP bar shows level progress. Defaults: one starting slot, 30 XP per level, one new slot per level, maximum nine slots. New slots apply to the next sentence. Default reward is round(score / 100 * 10). Settings live in `Data/ConversationSettings.asset`.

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
| 5 | Pronoun, Determiner, Adverb (including where and not) |
| 6 | Interjection |
| 7 | Conjunction |

Unlocks are cumulative; later levels continue adding word slots up to nine. The wheel greys out locked categories and categories with no known words. Learning is independent of category access. Simple early utterances such as one noun, car move, big red ball and car under table receive developmental structure credit, so XP progression does not require grammar the player cannot yet use. Later levels use the existing sentence parser.

## Recorded words

Assign an AudioClip in **Voice Clip** on each WordDefinition asset. A separate noun/verb usage can share the same clip. No recordings have been supplied or generated. Missing clips are silent. Player picks queue immediately; NPC words queue in spoken order on the addressed NPC's 3D AudioSource. The reply waits for player audio, and voiced replies remain visible until playback ends. Ending/cancelling a conversation stops its speech. WordVoicePlayer is independent of the replaceable controller and billboard art.

## Remote, TV and escape

DaycareStory on Communication System owns the sequence and scene references. Each new run starts at FindingWords with the remote back in the world and the TV power word unknown.

1. Talk to Mia and Max to learn their limited vocabularies. Mentioning remote to Mia now suffices for a clue; where and level five are not required. The clue is optional if the player finds the remote independently.
2. Mia answers with a randomly chosen clue: remote hide/sleep under table. The clue uses her own known word assets.
3. Click the TV Remote sprite while nearby, with or without a clue. It attaches to Remote Hand Anchor under Player Artwork and follows the billboard while walking. Its colliders are disabled while carried. It remains carried during the current run; a new run or progress reset restores its original world pose.
4. Approach the Television while carrying the remote. A TV Interaction Orb appears above it, matching the NPC orb artwork. Click it once to turn the TV on without opening dialogue. The TV lights up and teaches the story-only interjection Fuck, with **Word of Power learned: FUCK (Interjection)**. The orb hides after use. Ordinary NPC replies never leak this word.
5. At level six, interjections are usable. Say Fuck immediately followed by you anywhere in a sentence to the Daycare Worker by the door. Extra words before or after the phrase are allowed, including a full row of word orbs. The worker panics and runs roughly three metres away from the door, then collapses flat. The door opens immediately and stays open through the run, collapse and ten-second unconscious period.
6. Walk through the exit while the worker is panicking or unconscious: Freedom! Movement, camera orbit and world interaction stop at the ending; resetting progress restores them. If the window expires, the worker recovers and the phrase can be tried again.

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
