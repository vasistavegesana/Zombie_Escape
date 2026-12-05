# Zombie Escape

This Unity project is a playable top-down survival game built with original visuals. It includes a polished main menu, illustrated top-down character and zombie sprites, three selectable character classes, three levels, combat, pickups, a three-hit health system, and full win/lose flow.

## Prototype loop

1. Choose Survivor, Scout, or Guardian from the main menu.
2. Explore the abandoned offices with WASD or the arrow keys.
3. Collect the red security key, fight or avoid zombies with Space, and reach the exit.
4. Survive the night loading bay and reach rooftop access.
5. Collect the rooftop security key, cross the gated rooftop, and reach extraction.

The player has three health units. Each completed zombie hit removes exactly one unit; losing all three ends the run. Health packs restore one unit. Press R after a win or loss to return to the menu, or P during play to save a screenshot.

## Character classes

- Survivor: balanced movement speed and attack range.
- Scout: fastest movement with a more precise attack.
- Guardian: slower movement with the widest attack range.

## Rubric coverage

- Game environment: three distinct levels with offices, a loading bay, and a rooftop extraction zone, each with obstacles, signage, a locked passage, and an exit.
- Core mechanics: character selection, four-direction movement, pickups, inventory feedback, three-unit health, combat, locked areas, level progression, win condition, and lose condition.
- Gameplay: a complete three-stage start-to-extraction loop with thirteen enemies, health packs, and optional supply pickups.
- Presentation: custom tactical-horror menu, character stat cards, premium HUD, hit feedback, mission alerts, and polished result screens.
- Original art: distinct Survivor, Scout, Guardian, and infected sprites plus a glowing security-keycard objective with an animated beacon.
- AI implementation: zombies use a sampled, weighted 2D navigation grid and A-star pathfinding to route around solid obstacles. The grid assigns higher travel costs near obstacles, preventing corner-cutting and preferring clearer paths. A six-state behavior machine (Idle, Wander, Detect, Chase, Attack, and Search) remains planned work.

## Open and run

1. Open this folder in Unity 6000.5.8f1.
2. Open `Assets/Scenes/ZombieEscapePrototype.unity`.
3. Press Play.

The macOS app at `Releases/Zombie-Escape-macOS.zip` predates the third level. Build the current Unity project to play the rooftop stage. Unity cache, log, and per-user settings folders are intentionally excluded because Unity regenerates them automatically.

## Main source files

- `PrototypeBootstrap.cs`: generates the playable environment and game objects.
- `PlayerController2D.cs`: movement, facing, and melee combat.
- `ZombieController2D.cs`: temporary chase and attack behavior.
- `GameManager.cs`: menu, character selection, level flow, health, inventory, premium HUD, feedback, and result screens.
- `Pickup2D.cs`: keys, health packs, and supplies.
- `LockedDoor2D.cs`: key-gated security door.
- `ExitZone2D.cs`: validates the key and ends the run.
- `Assets/Resources/Sprites`: original transparent character, enemy, and keycard art used by the runtime.

## Final AI architecture

The current implementation separates basic pursuit from navigation: zombies pursue the player when close enough, while A-star computes a route around walls and furniture. The grid is rebuilt after each level is generated and after a locked door opens; call `WorldDecomposer2D.RequestRebuild()` after placing or removing other runtime obstacles. The planned state machine would add idle, wander, detection, attack, and search decisions on top of this navigation layer.
