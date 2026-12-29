# Hazardous Skills

A mod for SPT 4.1.7+ reintroduces three previously cut skills: Memory, Sniping, and Night Operations back into the game.

> Still in development. Some features still need more in-game testing, and many more skills may be added into the mod as time progresses.

## Skills

### Memory
Levels up as you train Physical and Practical skills.

| Perk | Effect |
|---|---|
| XP boost | Up to 25% more XP for other skills |
| Fade resistance | Up to 50% less skill fading |
| Elite | Skills no longer fade |

**Skill fading:** unused skills lose a little progress after each raid. By default this can't drop a skill's level.

### Sniping
Earns XP from kills of 50 m or more with a magnified scope. Longer shots and headshots earn more.

| Perk | Effect |
|---|---|
| Braced Aim | 15% less recoil while aiming |
| Prone Marksman | A further 15% less recoil while prone |
| Controlled Breathing | 30% longer breath hold |
| One Breath (elite) | A kill from 100 m or more while holding your breath refills it and nearly removes recoil on your next shot |

### Night Operations
Earns XP from moving and getting kills at night. (Night is defined as 22:00 to 06:00 raid time). Night Factory always counts, while Labs and day Factory never do.

| Perk | Effect |
|---|---|
| Night movement | Sprinting uses 30% less stamina |
| Night learning | 30% more skill XP |
| Night vision deals | 20% off night vision and thermal devices bought with money |
| Night Stalker (elite) | Bots must be 25% closer to spot you |

## Installation
1. Download the latest release.
2. Extract it into your SPT folder. The files should end up like this:

```
BepInEx/patchers/HazardousSkills.Prepatch.dll
BepInEx/plugins/HazardousSkills/HazardousSkills.dll
BepInEx/plugins/HazardousSkills/icons/
SPT_Runtime/user/mods/HazardousSkills.Server/
```

## Configuration
Press **F12** in game to open the BepInEx configuration menu. Each skill can be turned off, and its values adjusted.

## Debugging

### Console commands
These work both in and out of raid. Skill names are `Memory`, `Sniping` and `NightOps` (Should work with vanilla too).

| Command | Description |
|---|---|
| `hs_list` | Show all Hazardous skills |
| `hs_show <skill>` | Show a skill's level and points |
| `hs_set <skill> <points>` | Set points, from 0 to 5100 (100 per level) |

### Debug suite
Turn on **Debug Suite** under **Debug** in the configuration menu to show a test panel.

| Key | Action |
|---|---|
| F5 | Cycle all skill levels |
| F6 | Force night |
| F7 | Preview skill fading |
| F8 | Fake a 150 m headshot |
| F9 | Fake a night kill |
| F10 | Reset counters |

## Compatibility
- **Interface 1.1 Backport:** Turn off **1.2 skills list**, it screws with some of the cut skill options in the menu and is generally not needed.
- **SAIN:** Night Stalker is designed to work with or without it.
- **Skills Extended:** Not required but is designed to work alongside it.

## LLM Usage
- This mod was created with the help of a LLM, if this is not your thing then that's 100% fine.
- Please keep discussion respectful, and remember that behind every opinion is another human being.
- [:)](https://www.youtube.com/watch?v=YEXos2DJFN8)

## Footnote

Going forward, I will no longer be vibe-coding with my mods. Most of it has felt rather empty and soulless, and it makes me somewhat ashamed to work on something when I barely understand its inner workings.

It will likely take me a while to learn C#, so in the meantime, you’re free to create forks, fix or develop the mods further, or even steal any of the ideas from them for your own mods. ;)
