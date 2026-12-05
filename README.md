# Zombie Escape

A top-down Unity survival game by Vasista Vegesana, Chand, and Qi. Escape the Abandoned Offices, Night Loading Bay, and Transit Terminal by collecting each sector's keycard, passing its security door, and reaching the green exit.

## Play

Download and extract `Releases/Zombie-Escape-macOS.zip`, then open `Zombie Escape.app`. To edit the project, open the repository folder in Unity 6000.5.8f1, open `Assets/Scenes/ZombieEscapePrototype.unity`, and press Play.

- Title menu. Choose Survivor, Scout, or Guardian with **1**, **2**, or **3**. Press **Enter** to start, **H** for How to Play, or **C** for Credits.
- In game. Move with **WASD** or the **arrow keys** and press **Space** to strike ahead. **F1** toggles the zombie state labels for the presentation.
- Health. Green medkits restore one health unit. Starting a new sector restores full health. At zero health, the run ends. After winning or losing, press **R** or click **Return to Command** to return to the title.
- Strategy. Scout moves fastest, Guardian attacks over the widest area, and Survivor balances the two. Break sight behind solid walls or furniture to shake a pursuit. Yellow supplies add 100 points per unit and defeated zombies add 50 points each.

## Zombie AI

`ZombieController2D` controls behavior. Idle zombies turn to scan and then Wander near their spawn. Seeing the player triggers a short, amber Detect state. In Chase, A* guides the zombie toward the player. Attack has a windup and repeat cooldown. On losing sight or range, a zombie Searches the last known location and scans before returning to Idle. A sighting also alerts nearby idle or wandering zombies, which investigate the shared position.

`WorldDecomposer2D` samples the floor into a weighted grid. It blocks solid scenery, favors clearance, and disallows cutting diagonal corners. It resamples after a security door opens. Runners react and move faster. The Transit Terminal tracker prefers higher-clearance routes and searches longer.

## Credits

Vasista Vegesana, Chand, and Qi — project team. The environments and UI use Unity primitives and C#. Character, infected, and keycard sprites were generated for the project with OpenAI image generation. Tools include Unity, GitHub, and OpenAI Codex.

See [Presentation notes](PRESENTATION_NOTES.md) for the live walkthrough.
