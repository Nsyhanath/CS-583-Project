# Music

Put your music files in this folder, then open **Assets/StrikeZone/Resources/StrikeZoneSounds** in the
Inspector and drag each one into its slot. No code changes are needed.

| Slot | Plays | Notes |
| --- | --- | --- |
| Title Music | On the title screen | Loops |
| Alley Music | During a game | Loops. Turned down briefly while a strike or spare stinger plays |

For each track:

- **Format:** `.ogg` or `.wav`, 44.1 or 48 kHz, stereo. These are tracked by Git LFS.
- **Loop:** export it so the end runs straight back into the start, with no silence or reverb tail cut off at
  either end. In Unity's import settings, leave *Loop* handling to the game (the slot loops it).
- **BPM:** type the tempo into the slot's *Bpm* field. Beat-synced animation (the dancing pins) follows it.
- **Volume:** the slot has its own volume, so tracks can be balanced against each other without re-exporting.

The stingers (Strike, Spare, Gutter Ball, Game Over, High Score) and every other sound effect have slots in the
same asset. An empty sound effect slot plays a synthesized placeholder, so replace them one at a time as real
sounds are ready. Sound effect files go in `Assets/StrikeZone/Audio/SFX`.
