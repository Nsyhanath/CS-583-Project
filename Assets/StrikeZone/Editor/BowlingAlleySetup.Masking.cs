using TMPro;
using UnityEngine;

namespace StrikeZone.EditorTools
{
    /// <summary>
    /// The masking unit: the painted panels above the pins that hide the pinsetters, with a bar of lane
    /// numbers along the bottom. The picture is Lane/Textures/MaskingMural.png; swap that file to repaint it.
    /// </summary>
    public static partial class BowlingAlleySetup
    {
        const string MuralPath = TexDir + "/MaskingMural.png";
        const float MaskingZ = 17.95f;      // front face, just ahead of the head pin
        const float MaskingBottom = 0.62f;
        const float MuralBottom = 0.80f;
        const float MuralHeight = 1.848f;   // keeps the picture's proportions across all five lanes

        static void BuildMasking(Transform alley, Assets a)
        {
            var group = Group("Masking Unit", alley);
            int lanes = LaneCenters.Length;
            float width = lanes * NeighborOffset;
            float middle = MuralBottom + MuralHeight / 2f;

            for (int i = 0; i < lanes; i++)
            {
                float x = LaneCenters[i];
                Box("Panel " + (i + 1), group, new Vector3(x, middle, MaskingZ + 0.03f),
                    new Vector3(NeighborOffset - 0.004f, MuralHeight, 0.05f), a.trim, null);

                var picture = GameObject.CreatePrimitive(PrimitiveType.Quad);
                picture.name = "Mural " + (i + 1);
                Object.DestroyImmediate(picture.GetComponent<Collider>());
                picture.transform.SetParent(group, false);
                picture.transform.position = new Vector3(x, middle, MaskingZ + 0.003f);
                picture.GetComponent<MeshFilter>().sharedMesh = MuralSlice(i, lanes);
                picture.GetComponent<MeshRenderer>().sharedMaterial = a.masking;
            }

            // Rounded bar with the lane numbers, and a light tucked underneath that washes over the pins.
            Box("Number Bar", group, new Vector3(0f, (MaskingBottom + MuralBottom) / 2f, MaskingZ),
                new Vector3(width, MuralBottom - MaskingBottom, 0.12f), a.numberBar, null, 0.05f);
            Box("Bar Trim", group, new Vector3(0f, MuralBottom + 0.004f, MaskingZ - 0.02f), new Vector3(width, 0.022f, 0.05f), a.chrome, null, 0.01f);
            Box("Top Trim", group, new Vector3(0f, MuralBottom + MuralHeight + 0.01f, MaskingZ - 0.01f), new Vector3(width, 0.04f, 0.08f), a.chrome, null, 0.018f);
            Box("Pin Light", group, new Vector3(0f, MaskingBottom - 0.004f, MaskingZ + 0.02f), new Vector3(width, 0.014f, 0.03f), a.glowWhite, null, 0.006f);
            for (int i = 0; i < lanes; i++) LaneNumber(group, LaneCenters[i], i + 1);

            // Wall above and either side, so the panels are set into it.
            float top = MuralBottom + MuralHeight + 0.03f;
            Box("Header", group, new Vector3(0f, (top + CeilingY) / 2f, MaskingZ + 0.08f), new Vector3(RoomHalfWidth * 2f, CeilingY - top, 0.1f), a.trim, null);
            for (int s = -1; s <= 1; s += 2)
                Box("End Panel", group, new Vector3(s * (width / 2f + RoomHalfWidth) / 2f, CeilingY / 2f, MaskingZ + 0.04f),
                    new Vector3(RoomHalfWidth - width / 2f, CeilingY, 0.12f), a.trim, null);

            // The panels must not shade the pins from the lights out on the lane.
            foreach (var r in group.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        static Mesh MuralSlice(int index, int count)
        {
            float w = (NeighborOffset - 0.014f) / 2f, h = (MuralHeight - 0.012f) / 2f;
            float left = index / (float)count, right = (index + 1f) / count;
            var draft = new MeshDraft();
            draft.Quad(draft.Add(new Vector3(-w, -h), Vector3.back, new Vector2(left, 0f)),
                draft.Add(new Vector3(-w, h), Vector3.back, new Vector2(left, 1f)),
                draft.Add(new Vector3(w, h), Vector3.back, new Vector2(right, 1f)),
                draft.Add(new Vector3(w, -h), Vector3.back, new Vector2(right, 0f)));
            return draft.Save("Mural Slice " + (index + 1));
        }

        static void LaneNumber(Transform parent, float x, int number)
        {
            if (TMP_Settings.defaultFontAsset == null) return;
            var go = new GameObject("Lane Number " + number, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(x, (MaskingBottom + MuralBottom) / 2f, MaskingZ - 0.063f);
            var text = go.AddComponent<TextMeshPro>();
            text.font = TMP_Settings.defaultFontAsset;
            text.fontStyle = FontStyles.Bold;
            text.alignment = TextAlignmentOptions.Center;
            text.fontSize = 1.6f;
            text.color = Color.white;
            text.text = number.ToString();
            text.rectTransform.sizeDelta = new Vector2(0.4f, 0.2f);
        }
    }
}
