# Zombie Escape: five-minute final presentation

Target **4:40**, leaving 20 seconds under the five-minute limit. All three team members speak. One person operates the game while the others talk. Use the current Unity Game view or a fresh build: the packaged macOS app does not include sectors 4 and 5.

## Run of show

| Time | Speaker | What to show | What to say |
| --- | --- | --- | --- |
| 0:00–0:45 | Speaker 1 | Title screen; briefly open How to Play and Credits, then return | “Zombie Escape is a five-sector top-down survival game. We collect a keycard, unlock a security gate, and reach the green exit in each sector. The title screen includes instructions and credits.” |
| 0:45–1:25 | Speaker 1 | Select Scout or Guardian; start the game | “Class choice changes strategy: Scout moves quickly but has a smaller strike, Guardian is slower with wider reach, and Survivor balances both. Three hits end the run; medkits restore health and optional supplies improve the score.” |
| 1:25–3:20 | Speaker 2 | Live play in the offices: press F1, approach a zombie, use cover, then collect the key and open the door | “Our main AI combines six behavior states with weighted A*. Zombies idle and wander, detect a visible player, chase around obstacles, attack at close range, and search the last known location after losing sight. A sighting can alert nearby zombies. The navigation grid blocks walls, penalizes tight routes, and updates when a door opens.” Point out state labels as they change; do not wait for every state if it slows the demo. |
| 3:20–4:20 | Speaker 3 | Reach the first green exit to show Level 2, or let the player lose and press R to show the title loop | “The offices lead to the loading bay, transit terminal, treatment plant, and quarantine checkpoint. Each has a different obstacle layout and its own key, gate, enemies, and exit. After a loss or final victory, the result screen returns to the title with R.” Show whichever transition is reliable in rehearsal. |
| 4:20–4:40 | Speaker 3 | Leave the result or current sector visible | “The player’s route and class choice create strategy, while the zombie state machine decides what to do and A* determines how to get there. That is the central AI mechanic of our completed game.” |

## Live-demo route and cues

1. Before presenting, open `Assets/Scenes/ZombieEscapePrototype.unity` and enter Play mode. Confirm the five-level source is loaded; do not use the older packaged app.
2. Have the operator practice the first-sector path to the red keycard, security door, and northeast exit. Use **WASD/arrow keys** to move and **Space** to attack. **F1** shows zombie states.
3. For the AI demonstration, pause near a zombie long enough to see Detect and Chase. Move behind a solid object to show Search. Point to the route around the obstacle; avoid promising that all six labels will appear in sequence during one short chase.
4. Choose one ending for the live demo during rehearsal: reach the first exit to prove sector progression, or show a loss and **R** to prove the loop. The win screen requires completing all five sectors and is unlikely to fit in five minutes. If the instructor permits a brief supplementary image or clip, prepare one from a completed run; keep the live gameplay as the main demonstration.
5. Rehearse with a stopwatch twice. At **4:20**, Speaker 3 begins the closing line even if the operator has not reached the exit.

## Rubric check

| Deliverable #3 item | Evidence to show or say |
| --- | --- |
| Title, instructions, credits (15) | Speaker 1 opens both title pages. |
| Proposed complex AI (40) | Speaker 2 demonstrates states, obstacle routing, last-known-position search, and weighted A*. |
| Strategy (10) | Speaker 1 explains class tradeoffs; Speaker 2 uses cover, health, and combat choices. |
| Return after win/loss (10) | Speaker 3 shows R after a loss if time permits; otherwise describes both result paths accurately. |
| Live game demonstration (15) | The operator plays the current game in front of the class. |
| Everyone participates (5) | Each of the three speakers has an assigned section. |
| Clear speech and eye contact (5) | Pause gameplay during handoffs, face the audience, and keep explanations shorter than the listed times. |
