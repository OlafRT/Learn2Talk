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

NpcNonverbalResponse provides capsule reactions using a CharacterController: Amused/Pleased jumps; Frightened flees; Hurt turns away and refuses conversation. The old NPC CapsuleCollider is disabled to avoid duplicate collision. A small Facing Marker makes rotation visible. Fleeing uses collision/floor-edge probes and bounded distance/time rather than a NavMesh path planner.

Refusal belongs to the individual NPC for the current play session. Reset it with `ConversationPartner.AllowConversation()` or the component's **Allow Conversation Again** context menu. Existing reaction UnityEvents can drive replacement animation/AI.

ConversationReferent makes an object or another NPC referable: assign the WordDefinition assets that name it. TableTest is bound to the table word. For scary speech, references after a preposition are preferred, then nearby matching objects; otherwise the NPC flees from the speaker. This is a word-binding heuristic, not general language understanding. Strong emotion may cause a reaction despite incomplete grammar; grammar still dominates the score.

## Validation

Before cleanup, all 30 automated checks passed. After removing optional development files, Unity compilation, scene/prefab references and a Play Mode smoke check were performed. Prior checks covered XP, learning, word coverage, hold gestures, uniform word layout, movement during replies and physical jump/flee/refusal reactions. A standalone player build has not been run.
