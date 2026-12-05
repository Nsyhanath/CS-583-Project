using System;
using UnityEngine;

namespace StrikeZone
{
    /// <summary>Every sound effect the game can play. Each one has a slot in the SoundLibrary.</summary>
    public enum Sfx
    {
        BallRelease,
        Gutter,
        PinHit,
        PinClatter,
        Pinsetter,
        MeterLock,
        UiMove,
        UiSelect,
        Strike,
        Spare,
        GutterBall,
        GameOver,
        HighScore,
        PinDeck,
        PinWall,
        PinCrash,
        PinTopple,
        Cheer,
        CheerBig,
        Applause,
        PinImpact,
    }

    /// <summary>One sound effect. Several clips = a random one each time, so repeats don't sound identical.</summary>
    [Serializable]
    public class SfxSlot
    {
        [Tooltip("Leave empty to use the built-in placeholder sound.")]
        public AudioClip[] clips = new AudioClip[0];
        [Range(0f, 1f)] public float volume = 1f;
        [Tooltip("Random pitch change each play. 0.05 = up to 5% higher or lower.")]
        [Range(0f, 0.5f)] public float pitchVariation = 0.04f;
    }

    /// <summary>One piece of music. It should loop seamlessly.</summary>
    [Serializable]
    public class MusicTrack
    {
        [Tooltip("Leave empty for silence.")]
        public AudioClip clip;
        [Tooltip("Tempo of the track. Dancing pins and other beat-synced animation follow this.")]
        public float bpm = 120f;
        [Range(0f, 1f)] public float volume = 0.6f;
    }

    /// <summary>Background room noise. It loops with a short crossfade, so the clip needn't loop cleanly.</summary>
    [Serializable]
    public class AmbienceTrack
    {
        [Tooltip("Leave empty for silence.")]
        public AudioClip clip;
        [Range(0f, 1f)] public float volume = 0.5f;
    }

    /// <summary>
    /// All the game's audio in one asset: Assets/StrikeZone/Resources/StrikeZoneSounds.asset.
    /// Drag clips into the slots in the Inspector. Nothing else needs to change.
    /// Empty sound effect slots fall back to a synthesized placeholder; empty music slots are silent.
    /// </summary>
    [CreateAssetMenu(menuName = "Strike Zone/Sound Library")]
    public class SoundLibrary : ScriptableObject
    {
        public const string ResourceName = "StrikeZoneSounds";

        [Header("Music")]
        public MusicTrack titleMusic = new MusicTrack();
        public MusicTrack alleyMusic = new MusicTrack();

        [Header("Ambience")]
        [Tooltip("Room noise behind the main menu.")]
        public AmbienceTrack titleAmbience = new AmbienceTrack();
        [Tooltip("Room noise behind the game. Plays under the music.")]
        public AmbienceTrack alleyAmbience = new AmbienceTrack { volume = 0.35f };

        [Header("Ball")]
        public SfxSlot ballRelease = new SfxSlot();
        [Tooltip("Looping rumble while the ball rolls. Volume and pitch follow the ball's speed.")]
        public AudioClip ballRollLoop;
        [Range(0f, 1f)] public float ballRollVolume = 0.55f;
        public SfxSlot gutter = new SfxSlot();

        [Header("Pins")]
        [Tooltip("The ball hitting one pin: a heavy thump. Plays for every pin the ball touches.")]
        public SfxSlot pinHit = new SfxSlot { pitchVariation = 0.06f };
        [Tooltip("One pin hitting another pin: the bright clack. Plays many times in a crash.")]
        public SfxSlot pinClatter = new SfxSlot { volume = 0.8f, pitchVariation = 0.08f };
        [Tooltip("A pin landing on the lane: a lower wooden knock.")]
        public SfxSlot pinDeck = new SfxSlot { volume = 0.7f, pitchVariation = 0.08f };
        [Tooltip("A pin tipping over and rattling to rest. Once per pin. Empty = uses Pin Deck.")]
        public SfxSlot pinTopple = new SfxSlot { volume = 0.55f, pitchVariation = 0.1f };
        [Tooltip("A pin hitting a kickback or the back cushion: a padded thud.")]
        public SfxSlot pinWall = new SfxSlot { volume = 0.7f, pitchVariation = 0.08f };
        [Tooltip("A whole strike heard from a distance. Used by the lanes either side of the player's.")]
        public SfxSlot pinCrash = new SfxSlot { pitchVariation = 0.06f };
        [Tooltip("The weight of the ball arriving in the rack: one heavy crash under the pin-by-pin sounds. Empty = silent.")]
        public SfxSlot pinImpact = new SfxSlot { volume = 0.45f, pitchVariation = 0.04f };
        public SfxSlot pinsetter = new SfxSlot { volume = 0.5f };

        [Header("Meters and menus")]
        public SfxSlot meterLock = new SfxSlot { volume = 0.6f };
        public SfxSlot uiMove = new SfxSlot { volume = 0.4f, pitchVariation = 0f };
        public SfxSlot uiSelect = new SfxSlot { volume = 0.6f, pitchVariation = 0f };

        [Header("Stingers")]
        public SfxSlot strike = new SfxSlot { pitchVariation = 0f };
        public SfxSlot spare = new SfxSlot { pitchVariation = 0f };
        public SfxSlot gutterBall = new SfxSlot { volume = 0.8f, pitchVariation = 0f };
        public SfxSlot gameOver = new SfxSlot { pitchVariation = 0f };
        public SfxSlot highScore = new SfxSlot { pitchVariation = 0f };

        [Header("Crowd (empty = silent)")]
        [Tooltip("Crowd reaction to a strike.")]
        public SfxSlot cheer = new SfxSlot { volume = 0.7f, pitchVariation = 0.03f };
        [Tooltip("Added on top for a turkey or better, a perfect game, or a new high score.")]
        public SfxSlot cheerBig = new SfxSlot { volume = 0.8f, pitchVariation = 0.03f };
        [Tooltip("Crowd reaction to a spare.")]
        public SfxSlot applause = new SfxSlot { volume = 0.6f, pitchVariation = 0.03f };

        public SfxSlot Slot(Sfx sound)
        {
            switch (sound)
            {
                case Sfx.BallRelease: return ballRelease;
                case Sfx.Gutter: return gutter;
                case Sfx.PinHit: return pinHit;
                case Sfx.PinClatter: return pinClatter;
                case Sfx.Pinsetter: return pinsetter;
                case Sfx.MeterLock: return meterLock;
                case Sfx.UiMove: return uiMove;
                case Sfx.UiSelect: return uiSelect;
                case Sfx.Strike: return strike;
                case Sfx.Spare: return spare;
                case Sfx.GutterBall: return gutterBall;
                case Sfx.GameOver: return gameOver;
                case Sfx.HighScore: return highScore;
                case Sfx.PinDeck: return pinDeck;
                case Sfx.PinWall: return pinWall;
                case Sfx.PinCrash: return pinCrash;
                case Sfx.PinTopple: return pinTopple;
                case Sfx.Cheer: return cheer;
                case Sfx.CheerBig: return cheerBig;
                case Sfx.Applause: return applause;
                case Sfx.PinImpact: return pinImpact;
                default: return null;
            }
        }
    }
}
