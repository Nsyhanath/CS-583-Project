using UnityEditor;
using UnityEngine;

namespace StrikeZone.EditorTools
{
    /// <summary>Sound effects and music objects. Owned by feat/sound.</summary>
    public static partial class BowlingAlleySetup
    {
        const string SoundLibraryPath = "Assets/StrikeZone/Resources/" + SoundLibrary.ResourceName + ".asset";

        static void BuildAudio(BowlingLane lane, BowlingGame game)
        {
            EnsureSoundLibrary();
            // The AudioManager creates itself at runtime, so only the lane's own sounds need an object here.
            lane.gameObject.AddComponent<LaneAudio>();
        }

        /// <summary>Creates the sound library if it's missing. An existing one is never overwritten.</summary>
        [MenuItem("Strike Zone/Create Sound Library")]
        static void EnsureSoundLibrary()
        {
            if (AssetDatabase.LoadAssetAtPath<SoundLibrary>(SoundLibraryPath) != null) return;
            EnsureFolder("Assets/StrikeZone/Resources");
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<SoundLibrary>(), SoundLibraryPath);
            AssetDatabase.SaveAssets();
        }
    }
}
