# Cube Flyer

A 2D side-view game. You play a yellow cube (the BIRD) that stays in the center of the screen.
It always falls; press SPACE to push it up. Avoid red cubes (ENEMIES), green cubes (WALLS)
and the bottom edge of the screen.

## Run it
1. Unity Hub > Add > Add project from disk > select this `CubeFlyer` folder.
2. Open with Unity **6000.5.9f1** (Unity 6).
3. Open `Assets/Scenes/Game.unity` and press Play.

## Controls
| Key | Action |
|---|---|
| SPACE | Fly up (also starts / retries) |
| ESC or P | Pause / resume |
| Mouse | Menu buttons |

## Where things live (`Assets/Scripts`)
| Folder | Contents |
|---|---|
| Core | `GameManager` (states, spawning, scoring, collisions), `GameInput` |
| Gameplay | `Bird`, `BirdTrail`, `WallPair` (green walls), `Enemy` (red cubes) |
| Visual | `Visuals` (background, parallax, 2D lights, bloom/vignette/chromatic aberration/film grain), `Fx` (particles, explosion), `CameraShake` |
| Audio | `AudioManager`, `Synth` (all sounds and the music loop are generated in code) |
| UI | `UIController` (main menu, HUD, pause menu, game over), `UIEffects` (fades, hover, blink) |

Tuning values (gravity, flap strength, speed, gap size, enemy chance) are public fields
on the `Bird` and `GameManager` components.
