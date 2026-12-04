# Project X-Prime - Asset Pack (Muhammed)

Copy the `Sprites`, `Audio` and `Text` folders into `Assets/` in the Unity project.

## Sprites - import settings (select all PNGs in Unity)
- Texture Type: Sprite (2D and UI)
- Pixels Per Unit: 16
- Filter Mode: Point (no filter)
- Compression: None
- Sheets with several frames (strip, left to right, every frame 16x16):
  Sprite Mode: Multiple -> Sprite Editor -> Slice -> Grid By Cell Size 16 x 16

| File | Frames | Use |
|---|---|---|
| Player/player_idle.png | 2 | standing |
| Player/player_walk.png | 4 | walking |
| Player/player_jump.png | 1 | in the air |
| Enemies/robot_walk.png | 4 | patrol |
| Enemies/robot_chase.png | 4 | chase mode (red) |
| Enemies/robodog_walk.png | 2 | patrol |
| Enemies/robodog_chase.png | 2 | chase mode |
| Enemies/robodog_sleep.png | 2 | sleeping / charging |
| Enemies/turret_idle_warn_shoot.png | 3 | 0 idle, 1 warning, 2 shoot |
| Enemies/turret_bullet.png | 1 | 6x3 bullet |
| Enemies/alert_icon.png | 1 | 8x8 "!" over an enemy that sees the player |
| UI/icon_*.png | 1 | invention icons (16x16) |
| UI/hud_slot.png, hud_slot_selected.png | 1 | HUD slots (20x20) |
| UI/button_normal.png, button_hover.png | 1 | menu buttons (48x16) |
| UI/panel.png | 1 | pause menu panel (32x32) |

Buttons and panel: in the Sprite Editor set Border = 3 on all sides, then use Image Type "Sliced" so they stretch without blur.

## Audio
| File | When |
|---|---|
| SFX/jump.wav | player jumps |
| SFX/pulse_gun.wav | Pulse Gun shot |
| SFX/decoy.wav | Decoy is thrown / makes noise |
| SFX/turret_warning.wav | turret warning beep (before shot) |
| SFX/turret_shot.wav | turret fires |
| SFX/robot_alert.wav | enemy sees the player (chase starts) |
| SFX/lose.wav | player is caught |
| SFX/door_open.wav | door opens / next room |
| SFX/checkpoint_save.wav | auto save at a door |
| SFX/ui_click.wav | menu button |
| Music/music_loop.ogg | background music, 35 s, set Loop = on |

## Text
`Text/researcher_thoughts.txt` - hint lines for the R key and optional AI hologram lines. Edit them to fit your rooms.

## Sources and AI use (for section 4.7 and Appendix E)
All files in this pack were generated with Claude (chat) on 28.11.2026: the sprites were drawn as pixel maps in code, and the sounds and music were synthesised in code. No third-party assets or samples were used, so there is no outside licence to list.
Add this to Appendix E:

| Tool and setting | Date | Purpose | Where used | How checked / changed | Member |
|---|---|---|---|---|---|
| Claude (chat) | 28.11.2026 | Pixel-art sprites, UI pieces, sound effects, music loop and hint texts | Unity project: Assets/Sprites, Assets/Audio, Assets/Text | (write what you checked and changed) | Muhammed Elbedr Elden |
