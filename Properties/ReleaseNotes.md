Real Walking 0.10.14

- Compatibility: Supports first-person walking on the new park roads introduced with the Park Adventures update. Tested in Cities: Skylines II 1.7.0f1.
- Performance: Fixed periodic first-person camera stutter by reusing the camera system's controller reference instead of repeatedly searching the scene. The compatibility fallback now caches the component and reacquires it when destroyed or when the game world changes; camera state is still read live.
- Controls: Restored the game's native pause/resume shortcut in first person, including custom bindings. Walking and mouse look remain available while the simulation is paused.
