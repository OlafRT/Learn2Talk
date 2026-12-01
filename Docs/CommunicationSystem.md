# Learn2Talk communication system

Unity 6000.6.0f1, URP, Input System and uGUI.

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

The persistent purple bottom XP bar shows level progress. Defaults: three starting slots, 30 XP per level, one new slot per level, maximum nine slots. New slots apply to the next sentence. Default reward is round(score / 100 * 10). Settings live in `Data/ConversationSettings.asset`.

The database contains 338 word/category entries, including all 66 category entries from the supplied spreadsheet image. New games start with 14 words, covering all nine categories. Existing saved vocabulary and XP are preserved. Saves use the configurable PlayerPrefs key `Learn2Talk.Communication.v1`. `PlayerVocabulary.ResetProgress()` resets only this profile.

Create words through **Create > Learn2Talk > Word**, then add them to WordDatabase. Set category, initial availability, emotional values and relevant grammar fields. Keep permanent IDs unchanged after release. Noun/verb usages such as poop and fart are separate entries.

Emotions: Kind, Mean, Scary, Greeting, Sad, Silly. Verbs support Intransitive/Transitive/Linking uses and optional accepted subjects. Pronouns have case/number; nouns have number and standalone/mass-noun support; determiners may require singular/plural nouns.

**Learn2Talk > Expand Vocabulary** idempotently adds the curated catalogue and reapplies its starting-word flags. Change that starter set in VocabularyCatalogue if deliberately altering the base vocabulary. Ordinary word authoring does not require the menu.

NPC personalities have preferences, tolerances and an optional personal vocabulary. An empty NPC vocabulary uses all database words. Replies sample fresh words by category, weighted by personality/reaction. Only words actually spoken unlock. New discoveries queue top-centre **New word learned: ...** notifications; already-known words do not notify.

## NPC and object setup

ConversationPartner connects an NPC to the shared controller and its personality. WorldConversationInteraction scans for nearby NPC colliders, checks visibility, and supplies the player Transform as speaker. Assign its Interaction Camera and Player Origin when replacing the prototype controller. Use only one EventSystem in a scene.

ConversationGameplayGate's array contains the movement/look scripts paused during PlayerTurn. Replace those references when replacing the prototype controls.

NpcNonverbalResponse provides capsule reactions using a CharacterController: Amused/Pleased jumps; Frightened flees; Hurt turns away and refuses conversation. The old NPC CapsuleCollider is disabled to avoid duplicate collision. The physical capsule is hidden behind the camera-facing NPC Artwork sprite; the old Facing Marker is disabled. Fleeing uses collision/floor-edge probes and bounded distance/time rather than a NavMesh path planner.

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
| Person1Scared | Frightened or fleeing |
| Person1Angry | Hurt/offended or refusing conversation |

Expressions normally remain for four seconds; active fleeing/jumping overrides the timed expression, and refusal stays angry until conversation is allowed again. The artwork rotates toward the viewing camera while remaining upright by default. Keep Upright can be disabled for full camera-aligned billboarding. These are visual state images; existing nonverbal movement remains active.

For another NPC, add a SpriteRenderer child at its feet and NpcBillboardDisplay on its ConversationPartner object. Assign the renderer, camera and four sprite references. Hide an old mesh only when replacing its visual. The component does not add colliders or alter physics.

Close-range interaction correction: visibility rays ignore colliders in Player Origin's hierarchy. Previously, the third-person camera's ray hit the player's capsule first at 1.1–1.4 units, so the valid nearby NPC was incorrectly hidden. Scenery and other NPCs still block visibility. Player Origin should reference the player root, not the camera.

Manual regression checks: 1.1, 1.4, 2.0 and 2.8 units all expose the hold orb; an intervening cube blocks it, and deleting the cube restores it. Overhead reply projection matched its NPC anchor with zero pixel error before and after NPC/camera movement. Billboard alignment was 1.0, and all four requested sprites were observed switching correctly. Unity compilation and Console checks were clean. No temporary validation objects, profiles or new test folders were retained.

## Player billboard walking frames

Player now has PlayerBillboardAnimator and a Player Artwork SpriteRenderer child. PlayerIdle, PlayerWalkLeft and PlayerWalkRight are imported as transparent single sprites with matching bottom-centre pivots and 512 pixels per unit. The original capsule MeshRenderer is hidden, while the CharacterController and movement/camera setup remain in use.

The artwork faces the viewing camera, upright by default like the NPC. Actual horizontal displacement drives animation: the two walking frames alternate every 0.16 seconds while moving, and PlayerIdle returns when motion stops. Gravity/vertical settling and camera-only rotation do not animate walking. Frame Seconds, Movement Threshold and Keep Upright are adjustable on PlayerBillboardAnimator. The animator remains active when dialogue pauses the movement script, allowing it to show idle.

Play Mode verification observed both walking sprites during 2.82 units of physical movement, PlayerIdle after stopping, and billboard alignment of 1.0 after moving the camera. Compilation/Console checks were clean. No temporary validation scripts or objects were retained.
