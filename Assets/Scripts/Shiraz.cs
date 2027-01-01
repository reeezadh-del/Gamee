using UnityEngine;

// Scenery that gives the city its Shiraz look: signs, monument, mountain, curbs and trees.
public partial class Game
{
    static readonly string[] ShopNames = { "املاک", "نانوایی", "سوپر مارکت", "داروخانه", "کافه", "قنادی", "کتاب فروشی", "فالوده شیرازی" };
    Font signFont;
    Material textMaterial;

    // text facing the way "rotation" looks
    void Label(Transform parent, string text, Vector3 pos, Quaternion rotation, float height, Color color)
    {
        if (textMaterial == null)
        {
            signFont = Resources.Load<Font>("Font");
            textMaterial = new Material(Resources.Load<Shader>("Text"));
            textMaterial.mainTexture = signFont.material.mainTexture;
            Font.textureRebuilt += OnFontRebuilt;
        }
        var go = new GameObject("Text");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = rotation;
        var mesh = go.AddComponent<TextMesh>();
        mesh.font = signFont;
        mesh.fontSize = 64;
        mesh.characterSize = height * 10f / 64f;
        mesh.anchor = TextAnchor.MiddleCenter;
        mesh.color = color;
        mesh.text = text;
        go.GetComponent<MeshRenderer>().sharedMaterial = textMaterial;
    }

    void OnFontRebuilt(Font font)
    {
        if (font == signFont) textMaterial.mainTexture = font.material.mainTexture;
    }

    void ShopSign(Transform root, Vector3 pos, float face, string name)
    {
        Part(PrimitiveType.Cube, root, pos, new Vector3(0.1f, 0.85f, 4.4f), new Color(0.07f, 0.07f, 0.08f), false);
        Label(root, Persian.Fix(name), pos + Vector3.right * face * 0.07f, Quaternion.LookRotation(Vector3.left * face), 0.6f, new Color(1f, 0.82f, 0.2f));
    }

    // a stone gate in the style of Persepolis
    void Monument(Transform root, Vector3 p)
    {
        var stone = new Color(0.78f, 0.66f, 0.46f);
        var shade = stone * 0.82f;
        Part(PrimitiveType.Cube, root, p + Vector3.up * 0.4f, new Vector3(18, 0.6f, 10), shade, true);
        for (int s = -1; s <= 1; s += 2)
        {
            var q = p + new Vector3(s * 4.5f, 0, 0);
            Part(PrimitiveType.Cube, root, q + Vector3.up * 6, new Vector3(3, 11, 4), stone, true);
            Part(PrimitiveType.Cube, root, q + Vector3.up * 11.8f, new Vector3(3.8f, 0.7f, 4.8f), shade, false);
            Part(PrimitiveType.Cube, root, q + new Vector3(0, 4.5f, -2.1f), new Vector3(1.4f, 5, 0.2f), shade, false);
            var c = p + new Vector3(s * 8, 0, -3);
            Part(PrimitiveType.Cylinder, root, c + Vector3.up * 5, new Vector3(1, 5, 1), stone, true);
            Part(PrimitiveType.Cube, root, c + Vector3.up * 10.4f, new Vector3(2, 0.8f, 1.1f), shade, false);
        }
        Part(PrimitiveType.Cube, root, p + Vector3.up * 8.5f, new Vector3(6, 1.4f, 3), stone, false);
        var carved = Textured("stone", stone, 2f);
        var plain = Mat(stone);
        foreach (var r in root.GetComponentsInChildren<Renderer>())
            if (r.sharedMaterial == plain) r.sharedMaterial = carved;
    }

    void BuildShiraz()
    {
        var root = new GameObject("Shiraz").transform;

        // curbs
        var yellow = new Color(0.95f, 0.72f, 0.08f);
        var black = new Color(0.08f, 0.08f, 0.08f);
        var leaves = new Color(0.25f, 0.48f, 0.18f);
        for (int x = 0; x < Blocks; x++)
            for (int z = 0; z < Blocks; z++)
            {
                var p = new Vector3(Line(x) + Cell / 2, 0, Line(z) + Cell / 2);
                for (int i = 0; i < 8; i++)
                {
                    float d = -10.5f + i * 3;
                    var color = i % 2 == 0 ? yellow : black;
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Part(PrimitiveType.Cube, root, p + new Vector3(s * 12.1f, 0.09f, d), new Vector3(0.3f, 0.18f, 3), color, false);
                        Part(PrimitiveType.Cube, root, p + new Vector3(d, 0.09f, s * 12.1f), new Vector3(3, 0.18f, 0.3f), color, false);
                    }
                }
                // street trees
                for (int s = -1; s <= 1; s += 2)
                    foreach (var offset in new[] { new Vector3(s * 11.6f, 0, 0), new Vector3(s * 11.6f, 0, 11.6f), new Vector3(s * 11.6f, 0, -11.6f) })
                    {
                        Part(PrimitiveType.Cylinder, root, p + offset + Vector3.up * 1.7f, new Vector3(0.28f, 1.7f, 0.28f), new Color(0.55f, 0.50f, 0.40f), true);
                        Part(PrimitiveType.Sphere, root, p + offset + Vector3.up * 4f, new Vector3(2.2f, 2f, 2.6f), leaves, false);
                    }
            }

        // benches, hydrants and bins in front of the buildings
        for (int x = 0; x < Blocks; x++)
            for (int z = 0; z < Blocks; z++)
            {
                if ((x == 3 && z == 3) || (x + z * 3) % 7 == 2) continue;
                var p = new Vector3(Line(x) + Cell / 2, 0.1f, Line(z) + Cell / 2);
                Model("bench", models, p + new Vector3(10.5f, 0, 3), 5f).rotation = Quaternion.Euler(0, 90, 0);
                Model("firehydrant", models, p + new Vector3(-11.4f, 0, -7), 4f);
                if ((x + z) % 2 == 0) Model("dumpster", models, p + new Vector3(0, 0, 5), 4.5f);
                Model("trafficlight_A", models, p + new Vector3(11.4f, 0, 11.0f), 5f);
            }

        // blue road signs over the streets leading north
        for (int i = 2; i <= 4; i++)
        {
            var p = new Vector3(Line(i), 0, Line(3) + 13);
            Part(PrimitiveType.Cylinder, root, p + new Vector3(-5.2f, 3.2f, 0), new Vector3(0.22f, 3.2f, 0.22f), new Color(0.5f, 0.52f, 0.55f), true);
            Part(PrimitiveType.Cube, root, p + new Vector3(-2.6f, 6.4f, 0), new Vector3(5.4f, 0.15f, 0.15f), new Color(0.5f, 0.52f, 0.55f), false);
            Part(PrimitiveType.Cube, root, p + new Vector3(0, 5.8f, 0), new Vector3(4.4f, 2, 0.15f), new Color(0.04f, 0.22f, 0.65f), false);
            Label(root, Persian.Fix("شیراز"), p + new Vector3(0, 6.25f, -0.1f), Quaternion.identity, 0.8f, Color.white);
            Label(root, "Shiraz", p + new Vector3(0, 5.35f, -0.1f), Quaternion.identity, 0.65f, Color.white);
        }

        // mountain to the north, with the TV tower on top
        var rock = new Material(shader); rock.color = new Color(0.58f, 0.44f, 0.34f); rock.SetFloat("_Fog", 0.45f);
        var peak = Mountain(root, rock);
        var metal = new Material(shader); metal.color = new Color(0.82f, 0.82f, 0.85f); metal.SetFloat("_Fog", 0.3f);
        foreach (var piece in new[] { new Vector4(7, 2.2f, 7, 0), new Vector4(14, 5f, 0.9f, 0), new Vector4(20, 1f, 6, 0), new Vector4(29, 0.4f, 5, 0) })
            Part(PrimitiveType.Cylinder, root, peak + Vector3.up * piece.x, new Vector3(piece.y, piece.z, piece.y), Color.white, false)
                .GetComponent<Renderer>().sharedMaterial = metal;

        StaticBatchingUtility.Combine(root.gameObject);
    }

    Vector3 Mountain(Transform root, Material rock)   // returns the summit
    {
        const int w = 49, d = 13;
        var points = new Vector3[w * d];
        for (int z = 0; z < d; z++)
            for (int x = 0; x < w; x++)
            {
                float px = -300 + x * 12.5f, pz = 150 + z * 11f;
                float ridge = Mathf.Sin(Mathf.PI * z / (d - 1));
                float height = 28f * Mathf.Exp(-(px - 25) * (px - 25) / 12000f) + 8f + 10f * Mathf.PerlinNoise(x * 0.23f, z * 0.31f);
                points[z * w + x] = new Vector3(px, ridge * height - 2f, pz);
            }
        var triangles = new int[(w - 1) * (d - 1) * 6];
        int n = 0;
        for (int z = 0; z < d - 1; z++)
            for (int x = 0; x < w - 1; x++)
            {
                int i = z * w + x;
                triangles[n++] = i; triangles[n++] = i + w; triangles[n++] = i + 1;
                triangles[n++] = i + 1; triangles[n++] = i + w; triangles[n++] = i + w + 1;
            }
        var mesh = new Mesh { vertices = points, triangles = triangles };
        mesh.RecalculateNormals();
        var go = new GameObject("Mountain", typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(root, false);
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        go.GetComponent<MeshRenderer>().sharedMaterial = rock;
        return points[6 * w + 26];
    }
}
