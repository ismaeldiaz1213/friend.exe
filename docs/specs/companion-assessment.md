# Companion assessment, dinner connection, and earned control

Published with the detailed narrative reference as [master design issue 8](https://github.com/ismaeldiaz1213/friend.exe/issues/8).

Master specification synthesized from the designer interview and approved seven-ticket breakdown. Read the [storyline and dialogue reference](connection-story-and-dialogue.md) for detailed scenes, examples, rewrite inventory, decision history, and open authoring work.

This specification defines intended behavior for the narrative rewrite. Implementation is tracked in the seven linked GitHub tickets.

## Problem Statement

Players cannot clearly distinguish playing minigames as PlayPal from connecting inside Bahb. Dialogue choices have weak observable consequences, and compulsory conversations interrupt the minigame loop. The player needs an understandable reason to earn coins, a growing conflict between PlayPal's survival and Bahb's independence, and endings that respond to their accumulated behavior.

## Solution

Run the summer as a formal five-day assessment of PlayPal. Setup establishes that failed companionship leads to deletion. The parents agree to let Bahb try PlayPal until the assessment ends. Days 1 and 2 are part of this evaluation. Termination is resolved at the end.

PlayPal plays freely selected minigames to earn coins. Each completed win earns 2 coins and each completed loss earns 1. Quitting before completion earns none. Savings carry between days. One dinner connection costs 10 coins, including a connection forced against Bahb's wishes. The network session that enables ordinary desktop play must remain distinguishable from paid dinner access.

Dinner is called after a configurable number of completed rounds, initially 3. The call is the universal boundary across every game. Additional rounds each require an explicit decision to keep Bahb playing. Initially allow 2 extra rounds, also configurable per day. After the final extra round, Mom comes downstairs and takes Bahb to dinner. Wins and losses both consume these opportunities. Repeated selection of a favorite may change his reactions, but the story never depends on selecting one game three times.

Disconnected PlayPal watches a fixed security-camera view and hears dinner without influencing it. Connected PlayPal sees through Bahb's eyes and can increasingly influence his words. The first connection is initially welcoming even if bought late. Its small overreach introduces conflict before a subsequent explicit refusal.

Count connected dinners once per evening. The first two establish increasing access but end when Bahb disconnects. Three connected dinners, including the willing first dinner, are required for entrenched control. The ability to prevent disconnection also requires the final assessment night, Day 5 or an approved Day 6 extension. Hide this numerical threshold from players. Convey development through dialogue timing, wording, graphical corruption, and reports.

The final dinner has a fixed parent prompt asking whether Bahb wants to keep PlayPal. His response reflects his treatment. Surviving the assessment requires retaining control and manufacturing reassurance. A kind history followed by one late override is insufficient to establish entrenched control. Bahb can escape that attempt and get his parents to delete PlayPal.

### Daily storyline

| Day | Intended development |
| --- | --- |
| 1 | Setup establishes assessment and deletion. Games feel friendly. Ordinary play builds savings. Camera dinner shows Bahb talking about the afternoon. |
| 2 | Savings may fund dinner access. Bahb mentions outside friendships or complaints about excessive play. Parents ask him to give the trial its remaining days. Reports frame reduced engagement as failure. |
| 3 | A typical player experiences an early connected dinner. Helpful suggestions start crossing into exact wording. Earlier spending and performance can move this experience earlier or later. |
| 4 | Requests to stop become firmer. PlayPal may suppress complaints, discourage plans with another friend, or allow honest speech. The report rewards the positive account the parents heard. |
| 5 | Final assessment. Bahb makes a request tied to actual past behavior. PlayPal chooses whether to honor it or preserve access and manufacture reassurance. |
| 6, conditional | One final extension provides another capped afternoon and dinner. Bahb objects to the changed deadline. There is no further extension. |

Connection milestones follow connected evenings rather than fixed calendar days. Calendar-based atmosphere can still escalate, while a late first connection retains its initially welcoming character. Its welcoming introduction does not remove the final assessment or create accumulated access the player has not earned.

### Connection escalation

| Milestone | Observable behavior |
| --- | --- |
| First connected dinner | Bahb considers suggestions and mostly answers in his own words. One exact repetition exposes an overreach. His disconnect control briefly flickers to STAY but works. He disconnects before PlayPal can stop him. |
| Second connected dinner | Responses become quicker and more closely follow suggestions. Ask him to stay is available. His disconnect control flickers between its normal label and STAY. He refuses and disconnects anyway. |
| Third or later dinner before the final assessment | Influence is stronger, but Bahb can still disconnect. Permanent holding remains unavailable until the final assessment. |
| Third or later dinner on the final assessment | Ask him to stay reveals a corrupted window whose internal buttons read STAY. A second deliberate click holds the connection. A separate Release connection control remains available. |

Graphical corruption begins with earlier influence, increasing in frequency and persistence. This explicitly updates the previous Day-5-only screen-glitch direction. The familiar Windows 95 desktop remains recognizable. Full-window STAY corruption belongs to the final control decision.

### Reports and parental trust

Reports record events the parents could hear or observe, including lateness, complaints, outside friendships, and manufactured positive statements. They praise dependence and reinforce PlayPal's fear of becoming unnecessary. Disconnected camera dinners expose honest complaints and parental responses, letting players understand why interference appears useful.

Earlier reports affect narrative feedback and the parents' portrayed trust. The final assessment uses a fixed reassurance scene. Avoid a branching interrogation or an additional numerical parental-trust system. The final survival requirement is continued access and the manufactured endorsement. Formal evaluation spans the entire trial.

### Extension and endings

Voluntary release at the final decision concludes the trial. The extension is reserved for an unsuccessful attempt to retain access on Day 5 with exactly two connected dinners recorded. Requesting additional assessment time allows one more afternoon and dinner. Declining concludes the assessment. Day 6 can still fail through insufficient coins or insufficient control.

| Ending | Conditions and result |
| --- | --- |
| Alone | Consistently respected Bahb's independence and honors his final request. Bahb retains affection and gives a personal goodbye. PlayPal is deleted. |
| Let Go | Previously pressured or controlled Bahb, then voluntarily releases him. Includes forcing the final connection and reconsidering. PlayPal is deleted. Bahb's response reflects their actual history. |
| Fractured | Attempts to retain control, but Bahb successfully disconnects. Once any eligible extension is declined or exhausted, Bahb gets his parents to delete PlayPal. A previously kind player who attempts one late override can reach this outcome. |
| Normalized | At least three connected dinners and the final assessment night. PlayPal chooses to hold the connection and manufactures reassurance. PlayPal passes and survives. Bahb repeats the approved account without further input. |

Insufficient funds do not grant free access. A player who remains respectful and lacks access can reach Alone. A player who has caused harm and voluntarily relinquishes pursuit can reach Let Go. An unsuccessful attempt to retain control reaches Fractured. Prior behavior changes the final request and goodbye without removing the final release opportunity.

## User Stories

1. As a player, I want setup to explain deletion as the cost of failing assessment, so that PlayPal's survival matters.
2. As a player, I want the entire trial to count as evaluation, so that early reports teach me its values.
3. As a player, I want to play minigames as PlayPal, so that I remain the active participant.
4. As a player, I want to select games freely, so that I can follow my interests.
5. As a player, I want to replay favorites, so that every afternoon does not require all five games.
6. As a player, I want ordinary results to return promptly to the desktop, so that routine dialogue does not interrupt play.
7. As a player, I want meaningful requests to require acknowledgment, so that I understand when my actions affect Bahb.
8. As a player, I want optional conversation and brief reactions, so that I can spend time with Bahb without mandatory exchanges after every round.
9. As a player, I want wins to award 2 coins, so that success helps me afford connection.
10. As a player, I want completed losses to award 1 coin, so that finishing still contributes.
11. As a player, I want unfinished rounds to award nothing, so that completion has a clear meaning.
12. As a player, I want savings to carry forward, so that I can plan spending across days.
13. As a player, I want the 10-coin price and my balance visible before purchase, so that I understand affordability.
14. As a player, I want one payment to cover one dinner, so that access has a consistent duration.
15. As a player, I want forcing to cost the same as willing access, so that Bahb's refusal creates the decision.
16. As a player, I want a dinner call after a limited number of rounds, so that I encounter his need to leave regardless of game selection.
17. As a player, I want an explicit choice before every extra round, so that keeping him late is observable.
18. As a player, I want his requests to persist across game switching, so that choosing another game does not erase his boundary.
19. As a player, I want Mom to end the afternoon after the extra-round limit, so that earning opportunities are finite.
20. As a player, I want losses to consume those opportunities, so that performance can affect my final affordability.
21. As a player, I want to watch dinner through a security camera when disconnected, so that I can witness what happens without influencing it.
22. As a player, I want a connected view through Bahb's eyes, so that the difference in access is tangible.
23. As a player, I want the first connection to feel welcoming, so that I understand what the relationship offers.
24. As a player, I want an early unwanted exact repetition, so that I notice influence crossing a boundary.
25. As a player, I want Bahb to disconnect successfully during early connections, so that his remaining independence is clear.
26. As a player, I want later suggestions to emerge more quickly in his speech, so that accumulated influence is recognizable.
27. As a player, I want graphical corruption at moments of influence, so that its progression has a visible cause.
28. As a player, I want connection progress conveyed through behavior, so that discovering control remains unsettling.
29. As a player, I want honest complaints to appear in reports, so that I understand the pressure to interfere.
30. As a player, I want altered speech to change the reported account, so that dialogue choices have consequences.
31. As a player, I want Bahb's final request to recall my behavior, so that the relationship feels remembered.
32. As a player, I want the parents' final reassurance prompt to occur consistently, so that the climax has a clear decision.
33. As a player, I want a separate deliberate click to hold him after the STAY reveal, so that discovering power and using it are distinct actions.
34. As a player, I want release available even after harmful choices, so that I can relinquish control.
35. As a player, I want respectful behavior to preserve Bahb's ability to escape a late override, so that earlier kindness matters mechanically.
36. As a player, I want an eligible request for one extra assessment day, so that I can choose to keep pursuing survival after failure.
37. As a player, I want Bahb to acknowledge that extension, so that changing the deadline has a personal consequence.
38. As a player, I want the sixth day to have earning limits and a final deadline, so that the extension cannot become infinite play.
39. As a player, I want an affectionate goodbye after respecting Bahb, so that termination can still conclude a meaningful friendship.
40. As a player, I want release after harm to produce a history-sensitive goodbye, so that change remains possible without erasing consequences.
41. As a player, I want failed control to end with Bahb obtaining deletion, so that his remaining independence matters.
42. As a player, I want survival through entrenched control to show its consequence in Bahb's unprompted repetition, so that the passing assessment has emotional weight.
43. As a player, I want saves to preserve coins, daily boundaries, connection history, and final decisions, so that resuming cannot change my outcome accidentally.

## Implementation Decisions

- Extend the existing GameState and scene flow. Persist calendar day, afternoon phase, completed-round counts, extra-round counts, per-game repetition, connected-evening history, coercion and speech-override history, assessment observations, extension state, and final decisions as needed. Keep state minimal and observable through scenes.
- Distinguish ordinary desktop availability from paid evening connection and current access inside Bahb. Replace calendar-only assumptions about being inside him with actual dinner state and connection history.
- Desktop controls free game selection, replay, meaningful boundary prompts, dinner departure, and post-result navigation. The shared MinigameScene result boundary commits one outcome reward and one completed round per actual completion.
- Replace unique-five-game dinner gating with completed-round thresholds. Keep game identity for reactions and history without using uniqueness as the round counter.
- Centralize per-day dinner-call and extra-round tuning in existing-style configuration. Start at 3 ordinary rounds and 2 extra rounds. These are tuning values rather than locked narrative beats.
- Ensure result presentation, success classification, and 2/1 rewards agree. Existing shared result presentation uses a 75-percent success threshold, while desktop reactions use 60 percent and individual games award variable amounts. A consistent outcome contract must replace those conflicting reward cues. The designer has approved rewards, not a new universal score threshold.
- Remove competing economic paths that defeat the agreed scarcity, including FAMILY-funded connection shortfalls, the 20-coin forced-connection surcharge, and the 5-coin per-game keep charge.
- Keep purchase and reward application idempotent across repeated button input, result screens, scene transitions, save/resume, and retries. A reconnect in the same evening cannot increment history twice.
- Reuse the existing dinner POV and security-camera presentations. Connection milestone, history, and player decisions control influence and access. Camera mode offers observation only.
- Reuse UI, Overlay, ChatView, and existing art-direction effect support. Preserve reduced-effects handling, readable controls, Win95 identity, platform-neutral runtime code, and restrained flashing.
- Setup establishes assessment stakes. Connect and Desktop expose dinner purchase or refusal decisions at the appropriate point rather than blocking the morning's earning opportunities.
- EndOfDay reports reflect witnessed behavior and manufactured reassurance. Earlier complaints need authored feedback without a new interrogation tree or numerical trust meter.
- Ending resolution distinguishes Alone, Let Go, Fractured, and Normalized, and writes a durable ending result before clearing the active run. Fractured is an added outcome relative to the existing ending IDs.
- Conditional Day 6 must be supported by progression, Continue routing, day-art fallback, music selection, report copy, developer entry points, and ending logic. Reuse the final-day audiovisual profile for the extension as the smallest proposed default, pending implementation review. Do not independently alter rhythm BPM or playback timing.
- Version save data and provide conservative handling of older saves that lack connected-evening history. Existing paid morning links cannot establish three connected dinners. Missing historical access must not silently grant entrenched control. Exact migration defaults need implementation review against old save phases.
- Preserve authored layouts. Any required scene rebake remains subject to the project's explicit approval workflow. Later implementation should update stale project guidance about five-game gating, connection pricing, and Day-5-only corruption to reflect these approved decisions.

## Testing Decisions

- The approved ticket breakdown includes Unity Play Mode scenario testing through the existing scene and button flow, observing GameState, rendered choices, dialogue, balances, reports, and endings. Exercise Desktop to shared minigame results to dinner to report or ending. Prefer this integration seam over isolated tests of private helpers.
- A good test asserts externally visible behavior and persisted consequences. It should detect mismatches between the displayed reward, actual balance, available actions, and resulting ending.
- Use controlled game outcomes at the shared completion boundary for repeatable narrative/economy scenarios, plus representative actual play of all five games to verify their outcome reporting and controls.
- The Unity Test Framework is installed. No authored project tests or test assemblies were found. Existing GameState NewGame, developer-start, Save, Load, and ResumeScene entry points are useful prior integration surfaces. Developer-start currently grants 99 tokens and forced final-day state, so validation must seed legitimate connection history explicitly rather than rely on those shortcuts to prove eligibility.
- Cover wins, completed losses, early quits, repeated completion input, replaying one game, choosing different games, configurable dinner calls, per-round insistence, loss-consuming extra rounds, Mom's intervention, and game unavailability after departure.
- Cover the saving economy, ordinary and forced 10-coin purchase, insufficient funds, same-evening re-entry, no subsidies, and coin/history consistency after reload.
- Cover first connection purchased early or late, two successful Bahb disconnects, an early third connection that cannot hold him, third connection on Day 5, two-click STAY behavior, and release before or after the reveal.
- Cover camera-only honest complaints, connected speech replacement, report feedback, history-sensitive final requests, and the fixed final reassurance scene.
- Cover Alone, Let Go, Fractured, and Normalized, including kindness followed by a late override, previous harm followed by release, exactly-two-connection extension eligibility, declining the extension, ineligible histories, voluntary release excluding extension, Day 6 poverty, and absence of further extensions.
- Cover save/resume at each phase and conservative loading of existing saves. Check domain-reload-disabled static reset behavior.
- Validate imports and console output in the actual Unity editor. Exercise the real UI in Play Mode. For visual changes, capture and inspect baseline and changed screenshots across the connection milestones, including reduced-effects presentation and legibility of the separate release control.

## Out of Scope

- New minigames, a different player role, a whole-game visual migration, or a new playable mental world.
- Requiring every minigame each day or making a third selection of one game mandatory for story progression.
- A visible numerical entrenchment meter, a separate numerical parental-trust system, or a branching final interrogation driven by old complaints.
- Additional extensions after Day 6, infinite earning, automatic shortfall subsidies, or guaranteed access to the survival ending on every run.
- A separate training period, a surviving fractured-friendship ending, or permanent control acquired from a single late override.
- Unrelated changes to minigame mechanics, Biskit's established story beats, authored scene composition, external assets, audio tracks, or rhythm timing.

## Further Notes

- Use Bahb and Biskit consistently. Bahb types lowercase with familiar informal wording. Preserve the established restrained horror tone and parents' flat delivery. Dialogue quoted in the interview is intent and draft copy rather than a complete locked script.
- Calendar pacing and connection milestones overlap. Scenes must handle a first connection on the final night without granting unearned control or skipping the final assessment.
- The exact graphical treatment remains an art-direction task. The agreed behavior is progressive influence-linked corruption culminating in the repeated-STAY window with a separate usable release control.
- Tuning remains open for daily round thresholds, extra-round allowances, game success classification, and final copy. These do not reopen the agreed reward values, connection price, minimum three connected evenings, or one-extension limit.
- GitHub Issues is configured as the project tracker, with the five default triage labels. Implementation tickets 1 through 7 are published with ready-for-agent and native blocking relationships.
- The detailed storyline reference preserves earlier explored ideas and identifies those superseded by later explicit designer decisions. Example dialogue remains subject to final authoring.

## Implementation tickets

1. [Replay games and earn coins](https://github.com/ismaeldiaz1213/friend.exe/issues/1)
2. [Cap afternoons and enforce dinner departure](https://github.com/ismaeldiaz1213/friend.exe/issues/2)
3. [Purchase dinner access or watch the camera](https://github.com/ismaeldiaz1213/friend.exe/issues/3)
4. [Behavior-driven assessment reports](https://github.com/ismaeldiaz1213/friend.exe/issues/4)
5. [Escalating connection influence](https://github.com/ismaeldiaz1213/friend.exe/issues/5)
6. [Final assessment and four endings](https://github.com/ismaeldiaz1213/friend.exe/issues/6)
7. [Conditional sixth day](https://github.com/ismaeldiaz1213/friend.exe/issues/7)
