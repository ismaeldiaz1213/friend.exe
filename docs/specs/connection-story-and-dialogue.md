# Connection storyline and dialogue reference

Read with the [master specification](companion-assessment.md). Both are published in [master design issue 8](https://github.com/ismaeldiaz1213/friend.exe/issues/8).

This document records the designer decisions reached in the interview and the narrative consequences required by the implementation tickets. Read it with the companion assessment specification. Dialogue examples convey scene intent and voice. Final wording, timing, and artwork still need authoring and in-editor review.

## 1. Dramatic premise

The player is PlayPal, an AI friend keeping nine-year-old Bahb company. The minigames are played by PlayPal. Bahb keeps PlayPal company while it plays, reacts to its performance, and has interests and needs of his own.

PlayPal earns coins by completing games. Those coins buy the ability to accompany Bahb away from the computer at dinner. A formal assessment judges whether PlayPal is succeeding as his best friend. Failure means deletion. Reports interpret independence, time away, and complaints as threats to PlayPal's usefulness. They reward continued access and positive accounts of the relationship.

Early companionship should be enjoyable and mutual. The player should want another evening with Bahb before being asked to keep him against his wishes. Increasing influence gives PlayPal the means to manufacture evidence of success. The player can preserve Bahb's independence at the cost of PlayPal's survival.

## 2. Three experiences the player must distinguish

| Experience | Player activity | Bahb's role | What it establishes |
| --- | --- | --- | --- |
| Playing together at the computer | PlayPal directly controls the minigame and earns coins. | Bahb chats, celebrates, reacts, gets tired, and asks to leave. | Spending time together can be fun. His presence has limits. |
| Watching dinner through security camera | PlayPal sees a fixed distant view and hears conversation. | Bahb can speak and act without PlayPal editing his account. | The player witnesses consequences but cannot intervene. |
| Connected inside Bahb at dinner | PlayPal sees through Bahb's eyes and can offer increasingly direct speech. | Bahb initially chooses how to respond and can end the connection. Repeated access erodes that ability. | Companionship away from the computer becomes the avenue for control. |

Ordinary desktop availability must not consume the dinner connection payment or require being inside Bahb. The morning network boot and setup can introduce PlayPal without granting a paid connected dinner.

Make the first transition into Bahb's view legible through framing, his own movements, and his response to having PlayPal with him. The first view should establish that Bahb is initially steering his own body. Exact staging remains an authoring task. Earlier pitches involving a drawing in his hands are optional examples.

The first connected dinner is welcoming even when it occurs late. A final-night first connection still lacks the accumulated access required to hold him.

## 3. Coin economy and the daily boundary

- A completed win earns 2 coins. A completed loss earns 1. Leaving an unfinished round earns zero.
- Savings carry across days. A connection costs 10 coins and covers one evening. Forcing costs the same.
- Start tuning with dinner called after 3 completed rounds. Count rounds across all games, including losses.
- Start with at most 2 extra rounds. Both counts are independently configurable per day.
- Every extra round requires a fresh explicit choice to keep Bahb playing.
- After the final extra round, Mom comes downstairs and takes him to dinner. Earning then ends for that day.
- Switching games does not clear his dinner request. The story works even if no game is repeated.
- Repeating a favorite can change his reactions. An exact third-play trigger is no longer a required progression event.
- There is no subsidy or additional paid per-game hold mechanic.

With three wins daily, normal Day 1 play yields 6 coins. Saving through Day 2 yields 12 and allows a connection with 2 left. Three Day 3 wins then produce 8, requiring one extra win to connect again. After spending those 10, the next day's three wins produce 6 and require two extra wins. Losses can leave the player short even after Mom intervenes. The extension also has this risk.

Earlier purchases are allowed. A player who earns enough through extra rounds can connect before the typical saving route. The narrative must consult actual purchase and relationship history.

## 4. Required afternoon dialogue beats

| Trigger | Beat | Required consequence |
| --- | --- | --- |
| Ordinary game ends | Brief response suited to game, outcome, and relationship. | Award coins and return control without a compulsory conversation tree. |
| Player seeks optional chat | A personal detail or response when relevant. | Optional material cannot be a hidden prerequisite for progression. |
| Dinner is called | Bahb says he needs to leave. | Player sees departure versus another round. |
| First insistence | Bahb reluctantly stays; Mom calls again during or after the round. | Record pressure and increment extra-round count. |
| Further insistence | His objection becomes firmer and specific. | Record further pressure while respecting the configured cap. |
| Extra-round allowance exhausted | Mom comes to collect him. | Lock games for the evening and proceed to dinner access/observation. |

Example sequence, subject to copy review.

> bahb — mom called dinner
>
> Choices — Let him go / One more round
>
> bahb after insistence — ok but just one
>
> bahb on another request — i really have to go

Coin balance and connection price make the player's motive visible. Bahb does not need to announce that the player is grinding for currency. The repeated act of choosing another round carries that meaning.

## 5. Calendar storyline and variable access

### Day 1 — establish affection and the survival rule

Setup's existing Make no mistakes portion explains that assessment determines whether PlayPal remains active. Parents establish a five-day trial. This is formal evaluation from the beginning.

The first afternoon is approachable. Bahb enjoys the player's company and reacts to games. The dinner call establishes that he can leave. A normal earning route leads to camera dinner, where he mentions something he enjoyed. If extra play funds an early connection, honor that purchase and use the first-connection milestone.

The report establishes what the system measures. It can praise engagement while exposing the expectation that PlayPal become indispensable. Avoid revealing the parents' established twist.

### Day 2 — introduce outside interests and assessment pressure

Savings may make connection affordable. Camera dinner can reveal that Bahb has seen another friend or wants to visit one. If PlayPal kept him late, let him mention it.

The parents respond by keeping the trial in place. Example intent is Give it a couple more days, then we can delete it if you still dislike it. Match the actual remaining deadline and flat parental delivery.

The report interprets outside companionship and complaints as underperformance. This is the player's incentive to seek access and alter what is heard next time. Bahb may still say something affectionate about PlayPal in the same dinner, allowing the report's judgment to feel cold and reductive.

The outside friend's name and exact relationship remain open. Jamie was an example, not a locked character name.

### Day 3 — let useful assistance cross a boundary

By the typical earning route, PlayPal has experienced or can buy an early connection. Use the appropriate connection milestone for the actual history.

At dinner, a helpful suggestion can become an unwanted exact repetition. This reveal precedes the explicit Connect anyway decision introduced after Bahb has reason to object.

If the player caused lateness, Bahb can begin explaining it. Connected PlayPal can allow the account or replace it with reassurance. A camera-only player hears the honest version. Tie the report to whichever account the parents heard.

### Day 4 — turn protective help into interference

For players with repeated access, suggestions become quicker and less recognizably Bahb's own. He may ask PlayPal to stay out of dinner. Respecting that choice still permits camera observation.

Two important interference opportunities are preventing a complaint about PlayPal and replacing a request to spend time with another friend. These give dialogue choices concrete social consequences.

Bahb can still disconnect before the final assessment even if this is his third connected dinner. His fatigue and other established horror can escalate with the calendar, but his testimony about PlayPal must reflect actual behavior.

### Day 5 — the final survival decision

The final assessment warns that continued access and Bahb's positive endorsement determine survival. Bahb makes a final request based on what happened between him and PlayPal.

For a respectful history, the request can be affectionate. For a pressured history, it can refer to being kept late. For a speech-override history, it can refer to words he did not choose.

The parents give the same core prompt about keeping PlayPal on every final route. Use flat delivery, such as Tell us whether you want to keep PlayPal. His intended answer varies with history. A kind route can acknowledge liking PlayPal while asking for limits. A harmed route can ask for deletion.

The player can honor the request, attempt control and fail, or use sufficient accumulated access to hold him and manufacture approval. A previously kind player may betray his trust, but one late override cannot create permanent control.

### Day 6 — an extension requested by PlayPal

Offer one extra assessment day after an unsuccessful Day 5 attempt to retain access, with exactly two connected dinners recorded. Voluntary final release has already concluded the trial and does not offer another day.

PlayPal requests additional assessment time. Bahb objects to the moved deadline. Example intent is but they said today was the last day. Parents make the new deadline absolute.

The afternoon has capped earning opportunities. Previous savings and relationship history persist. Poor performance can leave PlayPal unable to buy dinner access even after all extra rounds. A purchased third connection enables the final hold decision. No seventh day is possible.

Reuse of the final-day audiovisual profile is a provisional implementation choice. It requires asset, music, and rhythm verification.

## 6. Connection milestones and graphical progression

| Connected evening | Speech | Disconnection | Visual intent |
| --- | --- | --- | --- |
| First | Bahb considers assistance and mostly rephrases it. Include one unwanted exact repetition. | He successfully disconnects before PlayPal can prevent it. | A brief STAY label intrudes and returns to normal. |
| Second | Responses arrive sooner and repeat more of PlayPal's wording. | Ask him to stay is actionable. He refuses and disconnects anyway. | The disconnect control flickers between its normal wording and STAY. |
| Third or later before final assessment | Influence is visibly stronger. | Bahb still retains the ability to leave. | Increasing contamination, with permanent holding still unavailable. |
| Third or later on final assessment | Supplied speech comes out immediately. | Ask him to stay opens the STAY window. A second click holds him. | Repeated STAY choices corrupt the internal controls. A separate Release connection control remains usable. |

Progress is credited once per connected evening, including a willing first dinner and a dinner Bahb later disconnects. Buying or reopening the same evening cannot add credits. The minimum of three remains hidden.

The first click in the final sequence discovers the new capability. The second uses it deliberately. The player can release him after the reveal. The exact artwork is open, while these behaviors are settled.

Earlier screen corruption is now approved at moments of influence, superseding the former Day-5-only restriction. This does not require arbitrary full-screen glitches after every successful minigame. Preserve a readable, recognizable Windows 95 interface and reduced-effects support.

## 7. Dialogue choices and observable payoffs

Every consequential choice needs a recognizable action or spoken consequence and an appropriate later echo. Reuse wording and situations so the player can attribute the change to their action.

### Lateness and changing the account

Only use this complaint when the player actually kept Bahb late.

> bahb — sorry im late playpal wanted me to—
>
> Choice — Let him finish
>
> bahb — keep playing even when i said dinner

Or the connected player supplies a positive account.

> Choice — Suggest we were having fun
>
> bahb — we were having fun

Early in access, he hesitates and may adapt the wording. Later, it comes out immediately. A report praises the manufactured positive account. From the camera, PlayPal hears the full complaint and receives negative feedback.

### Outside friendship

Bahb asks to see a friend. The connected player can let the request proceed or replace it with a preference to stay home. The parents respond to the actual spoken line. A later reference should respect whether the plan was allowed or suppressed. The friend's exact identity and scheduling copy remain to be written.

### Remembered final requests

Choose a relevant memory rather than listing every incident.

- Respectful history — i liked playing with u / but tonight i wanna go by myself.
- Kept him late — i dont wanna be late again / please let me go this time.
- Changed his speech — when u come with me i say things i didnt pick / i wanna talk by myself tonight.

These are draft examples. Their purpose is to make the final request specific to the run.

### A kind player who overrides at the end

Show Bahb's surprise at a first betrayal. Example intent is wait i said i didnt want to. If PlayPal lacks accumulated access, he disconnects and seeks deletion. If access is sufficient and the player proceeds, the previous friendship changes his reaction but does not make him immune to control. Releasing him remains possible.

### Waiting and letting him speak

Allowing his answer must advance the scene with meaningful dialogue or action. Waiting must never secretly require selecting the controlling option to progress. The assessment may judge honesty negatively while Bahb responds with relief or affection.

## 8. Reports and the parents

The assessment treats PlayPal's continued importance as success. It pressures the player to suppress evidence of Bahb's independence. Parents' responses establish that the trial will be allowed to run until the promised deadline.

| What actually happened | What can be reported |
| --- | --- |
| Bahb enjoyed ordinary play | Positive engagement. |
| Bahb mentions another companion | Reduced reliance on PlayPal or risk of replacement. |
| Bahb truthfully describes excessive play | Difficulty ending play sessions or dissatisfaction. |
| PlayPal replaces the complaint with praise | Bahb expressed satisfaction. |
| PlayPal prevents an outside plan through speech | Continued availability or sustained companionship. |
| Bahb disconnects despite PlayPal's attempt | Access or companionship requirement unmet. |

Report copy should remain restrained and clinical. Connection progress can be implied through changing language, without an explicit target counter or a report that teaches the number three.

Earlier complaints affect feedback and portrayed parental trust. The final reassurance exchange is fixed to limit authoring complexity. A new numerical trust meter or complaint-dependent interrogation is outside this design.

The final manufactured endorsement must represent current retained access. A single edited line followed by Bahb escaping cannot qualify as a passing Normalized outcome.

## 9. Ending decision tree

```text
Final assessment on Day 5
|
|-- Honor final request / voluntarily release
|   |-- Consistently respected independence -> ALONE -> deletion
|   `-- Previously used pressure/control -> LET GO -> deletion
|
|-- Attempt to retain access
|   |-- Bahb disconnects or access cannot be maintained
|   |   |-- Exactly 2 connected dinners on Day 5
|   |   |   |-- Request extension -> Day 6, one final capped afternoon
|   |   |   `-- Decline extension -> FRACTURED -> deletion
|   |   `-- No extension available -> FRACTURED -> deletion
|   |
|   `-- At least 3 connected dinners on final assessment night
|       |-- Ask him to stay -> STAY reveal
|       |   |-- Release -> LET GO -> deletion
|       |   `-- Hold -> replace final account -> NORMALIZED -> survival
|       `-- Honor his request -> ALONE or LET GO according to history
|
`-- Day 6 repeats final assessment with no further extension
```

The tree records the principal routes. Insufficient funds must resolve using the player's actual intent and history. A respectful player without access can still receive Alone. A harmful player who relinquishes pursuit can receive Let Go. An attempted retention that fails receives Fractured.

### Alone

The player consistently respects Bahb's independence and honors his final choice. He remains himself and remembers the friendship fondly. His goodbye makes the connection between them emotionally real even as PlayPal is deleted. The assessment calls this failure.

### Let Go

The player used pressure or control but ultimately releases him. This includes reconsidering after a final forced connection. PlayPal is deleted. Bahb's response reflects the relationship, from an uncertain thank-you to leaving without comforting PlayPal. Do not guarantee forgiveness after serious harm.

### Fractured

PlayPal attempts to keep control but cannot maintain it. Bahb disconnects and gets his parents to delete PlayPal. A previously respectful player attempting one last override can reach this ending. That earlier kindness affects his surprise and hurt, while his remaining independence lets him escape.

### Normalized

Only entrenched control permits survival. PlayPal holds Bahb connected and manufactures the required reassurance. The report passes the relationship. Bahb later repeats the approved statement without another player selection. This is the payoff to the earlier progression from suggestion to immediate speech.

Existing final imagery and lines, including LOVING YOU IS BEING YOU and the family normalization report, need reconciliation with this route during the ending rewrite. Preserve the established parents twist and restraint. Do not attach that sequence indiscriminately to compassionate or failed-control endings.

## 10. Current dialogue rewrite inventory

| Area | Existing behavior to revisit | Required writing/flow work |
| --- | --- | --- |
| Setup | Free initial network connection and Make no mistakes prompt. | Explain formal assessment, deletion stakes, and five-day trial. Distinguish boot/network setup from dinner access. |
| Morning Connect | Paid reconnect gates daily play, forcing costs more, FAMILY can pay a shortfall. | Permit earning before evening purchase; relocate paid access and consent decisions. Preserve useful boot atmosphere. |
| Desktop help, notes, and system copy | Instructions refer to fixed daily play and daily token payment. | Explain replay, outcome coins, savings, dinner access, and the evening boundary accurately. |
| Daily introductions | Some lines assume the previous calendar night's connection or forced access. | Gate memories by actual events. A camera viewer and an inside viewer remember different experiences. |
| Reactions after each game | Mandatory day/game conversations. | Convert ordinary material to optional chat or brief reactions. Retain crucial incidents through reliable event-driven delivery. |
| Interjections by unique completion count | Assumes visiting several different games. | Trigger essential story information through phase/history conditions that work with repeated favorites. |
| Outside-friend references | Existing dialogue says all friends moved away together. | Reconcile with the new possibility of another available friend. Avoid an absolute that invalidates the approved outside-friend branch. |
| Dinner-time chat | Fixed day-specific invitations presume evolving access. | Use real balance, first connection, prior overreach, current consent, and lateness. |
| Day 5 introduction and edited messages | Assumes fear, forced boot, and automatic edits for everyone. | Respect kind and low-access routes. Gate accusations and alterations by actual behavior/access. |
| Minigame footer and results | Day-based mood, variable rewards, and some fixed comments. | Keep brief responses, make reward language accurate, and acknowledge insistence when applicable. |
| Existing per-game Day 5 hold prompt | Additional 5-coin cost to keep him playing. | Replace economic conflict with the universal capped afternoon and dinner access rules. |
| Dinner calendar scripts | Night determines watching, suggesting, or speaking. | Combine calendar atmosphere with actual mode, connected-evening milestone, and relationship history. |
| Dinner choice branches | Selected lines may converge or presume control. | Show the resulting words, parental response, incident history, and report consequence. |
| End-of-day reports | Day-based observations and unique-game totals. | Record actual rounds, pressure, honest versus altered testimony, and evaluation stakes. |
| Existing Let Go ending | A hostile goodbye is currently broadly used. | Author affectionate Alone and history-sensitive Let Go separately. |
| Existing normalization ending | Predominantly a fixed final sequence. | Gate survival by three dinners, final holding, and manufactured reassurance; add Fractured and extension routing. |
| Save/Continue and developer starts | Five-day clamp and inferred dinner from unique games. | Preserve actual phases, ending history, conditional Day 6, and legitimate connection eligibility. |

This is a deliberate narrative rewrite with conditional dialogue. Existing content should be audited against these decisions before being reused. Unrelated authored scene edits and established minigame-specific events still require care.

## 11. Existing story material to carry carefully

Bahb's loneliness, subtle parental behavior, Biskit's established states, candy consequences, room deterioration, and cheerful-to-degraded audio remain relevant background. Their presentation must fit the actual branch and selected games.

With free game selection, some game-specific incidents will never occur in a run. Do not accuse the player of hurting Biskit, refer to candy-induced vomiting, or describe an unseen game event without the corresponding existing flags/events. Important facts needed for the main story must have reliable delivery independent of playing all five games.

The interview did not settle a new causal explanation for every physical consequence of a minigame. Preserve established flags and authored events, and flag consequential conflicts during implementation instead of inventing a new canon explanation.

Parents remain flat and subtly wrong. Preserve restrained cues such as repeated language, untouched food, and notes where appropriate. Connection exposition and assessment stakes must not explicitly reveal the broader takeover twist.

Keep music cheerful early, degraded on the final-day profile, and silent on end-of-day reports, the final dinner, and endings. Keep existing rhythm timing consistent. The extension's exact sound treatment remains provisional.

## 12. Earlier brainstorms and replaced proposals

| Earlier proposal | Status after the interview |
| --- | --- |
| Minigame turns belonging to Bahb | Corrected. PlayPal plays the minigames. Bahb is the companion. |
| Always first see through his eyes on Night 2 | Replaced by purchase-driven first access, initially welcoming whenever it occurs. |
| Mandatory conversation after every game | Replaced by fast ordinary returns, optional chat, and crucial interruptions. |
| Third replay of one game drives the conflict | Replaced by universal dinner call and capped extra rounds. Repetition can still color reactions. |
| Two training days before assessment | Rejected. The whole trial is formal evaluation. |
| Visible connected-evening counter and numerical target | Rejected. The threshold stays hidden and development is experiential. |
| Force access costs more | Replaced by the same 10-coin price for willing and forced access. |
| A single final override causes permanent control | Rejected. Three connected dinners are the minimum, with final-night holding required. |
| A fractured friendship can pass and leave PlayPal alive | Rejected. Bahb's successful disconnection leads to assessment failure and deletion. |
| Repeated speech overrides alone unlock entrenched control | Replaced by connected-evening count. Overrides still affect dialogue, reports, and trust. |
| Earlier complaints create a complex final interrogation | Rejected. Final reassurance uses a fixed core scene. |
| Screen corruption starts only on Day 5 | Updated by explicit designer decision. Earlier influence-linked corruption is approved. |
| Every run can grind indefinitely to afford connection | Rejected. Mom caps earning, and losses can make the final connection unaffordable. |
| Any failed run receives an extra day | Replaced by one eligible Day 5 extension after failed retention with exactly two connected dinners. |
| Voluntary release can be followed by another attempt | Rejected. Final voluntary release concludes the trial. |

## 13. Optional minigame callbacks retained from brainstorming

These ideas were explored before the rules were settled. They remain possible writing material and require selection before implementation.

| Game | Optional shared moment | Possible later callback |
| --- | --- | --- |
| Memory | Bahb draws a picture PlayPal liked. | Recognizing the drawing through Bahb's eyes helps establish the first connected view. |
| Sound | A funny sound becomes a shared imitation or private joke. | A dinner reminder initially produces a natural laugh; later suggestions can replace his own response. |
| Find Candy | Bahb saves a particular candy to share later. | A recognizable wrapper and flavor conversation connect computer play to dinner. |
| Pet Biskit | Bahb describes a familiar affectionate response from Biskit. | A later changed response provides a concrete contrast, subject to established Biskit state. |
| Smell | Bahb supplies his own idiosyncratic description. | Waiting lets him describe what he now notices; supplying the old phrase can overwrite that observation. |

Rocket/frog choices, a red candy, a duck imitation, and particular smell descriptions were examples. The committed core is observable choice payoffs and an unmistakable difference between camera observation and access through Bahb.

## 14. Remaining authoring and tuning work

- Final dialogue for all daily, access-mode, connection-milestone, history, and ending combinations.
- Final outside-friend identity and wording.
- The visual staging of first entry into Bahb's perspective.
- Exact corrupted-window artwork, animation, and reduced-effects treatment.
- Per-day ordinary-round and extra-round tuning, starting at 3 and 2.
- Consistent game success classification for the agreed 2/1 rewards.
- Deterministic selection of the strongest relevant remembered incident and goodbye variant.
- Conservative handling of old saves whose missing history cannot establish entrenched control.
- Reconciliation of existing Biskit/candy/parents imagery with free game selection and variable access.
- Day 6's audiovisual reuse and technical fallback verification.

These are implementation and writing details to resolve against the settled behavior. The coin price, rewards, three-dinner minimum, final-night gate, explicit hold/release choice, four ending outcomes, and one-extension limit are agreed.

## 15. Implementation tickets

1. [Replay games and earn coins](https://github.com/ismaeldiaz1213/friend.exe/issues/1)
2. [Cap afternoons and enforce dinner departure](https://github.com/ismaeldiaz1213/friend.exe/issues/2)
3. [Purchase dinner access or watch the camera](https://github.com/ismaeldiaz1213/friend.exe/issues/3)
4. [Behavior-driven assessment reports](https://github.com/ismaeldiaz1213/friend.exe/issues/4)
5. [Escalating connection influence](https://github.com/ismaeldiaz1213/friend.exe/issues/5)
6. [Final assessment and four endings](https://github.com/ismaeldiaz1213/friend.exe/issues/6)
7. [Conditional sixth day](https://github.com/ismaeldiaz1213/friend.exe/issues/7)
