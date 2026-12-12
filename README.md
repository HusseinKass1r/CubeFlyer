# Cube Flyer

A 2D side-view game. You play as a yellow cube (the BIRD) that stays in the center of the screen.
It always falls; press SPACE to push it up. Avoid the red cubes (the ENEMIES), green cubes (the WALLSS) 
And the bottom edge of the screen.

# Run it
1. Unity Hub > Add > Add project from disk > select ‘CubeFlyer’ folder.
2. Open with Unity (6000.5.9f1).
3. Open 'Assets/scenes/Game.unity’ and press play.

Controls:
Keys/Actions
[ SPACE ] Fly up, (also start/retry).
[ ESCAPE or P ] (pause/ resume).
[ MOUSE ] (Menu buttons).

## Where things live (Assets/Scripts)
[ FOLDER] [ CONTENTS ]
# [ CORE ] GameManager (states, spawning, scoring, collisions), {GameInput}
# [ GAMEPLAY ] Bird, BirdTrail, Wallpair (green walls), Enemy (red cubes)
# [ VISUAL ] Visuals (background, parallax, 2D lights, bloom/vigenette/chromatic aberration/film grain), FX (particles, explosions), CameraShake
# [ AUDIO ] AudioManager, Synth (all sounds and the music loop are generated in code)
# [ UI ] UICcontroller (main menu, HUD, pause menu, game over), UIEffects (fades, hover, blink)

Tuning values (gravity, flap strength, speed, gap size, enemy chance) are public fields
on the “Bird” and “GameManager” components.
