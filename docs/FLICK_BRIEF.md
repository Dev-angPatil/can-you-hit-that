# Flick brief — what to send per flick

Drop images in `flicks/<NN>-<short-name>/` (e.g. `flicks/01-door-swing/`) plus a filled copy of the template below as `brief.md`.

## Images (most important first)

1. **start.png**: the frame just **before** the flick starts (crosshair on the pro's held angle). Full screen, no crop.
2. **shot.png**: the frame **at** the kill shot (crosshair on the enemy's head).
3. **enemy.png**: the frame where the enemy **first becomes visible**, if different from 1.
4. **minimap.png** or a rough top-down sketch: where the shooter and enemy stand, and the walls/boxes around them. A phone photo of a paper sketch is fine.
5. Optional: 1–3 extra screenshots looking around the spot (left/right/behind) so I can build the surroundings.

Tips:
- Uncropped 16:9 screenshots let me turn pixel distances into angles (103° horizontal FOV unscoped, narrower when scoped).
- If the enemy is off-screen in `start.png`, send a few in-between frames during the flick so I can track how far the view turned.

## brief.md template

```
Title:            (e.g. "Door Swing")
Player / team:    (for the reference card; can leave blank)
Map / area:       (e.g. "A site, from main")
Weapon class:     Pistol | Rifle | Marksman | Light Sniper | Sniper
Scoped:           yes / no
Enemy movement:   static | strafing left/right (rough speed) | jiggle
Pro time:         frames from enemy visible to shot, and the clip fps (e.g. 9 frames @ 60 fps)
Distance guess:   (metres, rough is fine)
Notes:            anything special (jump, crouch, through smoke, height difference)
```

## What I build from it

- A `FlickSet` class (map slice in our own original style; inspired by, not copying the real map).
- A challenge entry: start view, flick angle, distance, weapon, pro time.
- You test it with the scripted run, tell me what feels off, I adjust.
