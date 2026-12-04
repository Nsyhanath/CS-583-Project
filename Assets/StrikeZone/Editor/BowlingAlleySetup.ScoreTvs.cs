using UnityEngine;

namespace StrikeZone.EditorTools
{
    /// <summary>The pair of TVs that hangs over each lane. ScoreTv draws the pictures on them.</summary>
    public static partial class BowlingAlleySetup
    {
        static ScoreTv BuildScoreTv(Transform parent, float x, int laneNumber, Assets a)
        {
            const float bezel = 0.015f;
            Vector2 wide = ScoreTv.WideSize, narrow = ScoreTv.NarrowSize;
            float wideX = -(narrow.x + bezel * 2f + 0.012f) / 2f;
            float narrowX = (wide.x + bezel * 2f + 0.012f) / 2f;

            var root = Group("Score TVs " + laneNumber, parent);
            root.position = new Vector3(x, 1.9f, 1.9f);
            var tv = root.gameObject.AddComponent<ScoreTv>();
            tv.laneNumber = laneNumber;
            tv.wideMount = Panel("Wide TV", wideX, wide);
            tv.narrowMount = Panel("Narrow TV", narrowX, narrow);

            // Hung from the ceiling: one rail behind both screens, on two poles.
            Box("Rail", root, root.position + new Vector3(0f, 0.12f, 0.085f), new Vector3(1.3f, 0.05f, 0.035f), a.trim, null, 0.012f);
            float drop = CeilingY - root.position.y - 0.12f;
            for (int s = -1; s <= 1; s += 2)
                Shape("Pole", root, new Vector3(s * 0.45f, 0.12f, 0.085f), Cylinder("TV Pole", 0.016f, drop), a.trim);
            return tv;

            Transform Panel(string name, float offset, Vector2 size)
            {
                var panel = Group(name, root);
                panel.localPosition = new Vector3(offset, 0f, 0f);
                panel.localRotation = Quaternion.Euler(-9f, 0f, 0f); // tipped down toward the bowler
                Shape("Frame", panel, new Vector3(0f, 0f, 0.024f),
                    RoundedBox(new Vector3(size.x + bezel * 2f, size.y + bezel * 2f, 0.04f), 0.012f), a.tvBody);
                return Group("Screen", panel);
            }
        }
    }
}
