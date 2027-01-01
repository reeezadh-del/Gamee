using UnityEngine;

// Ready-made models (KayKit City Builder Bits, CC0) and textured materials.
public partial class Game
{
    Material atlas;
    readonly System.Collections.Generic.Dictionary<string, Material> textured = new System.Collections.Generic.Dictionary<string, Material>();
    Transform models;   // kept out of static batching, which needs readable meshes

    Material Textured(string name, Color tint, float tiling)
    {
        Material m;
        var key = name + tiling;
        if (textured.TryGetValue(key, out m)) return m;
        m = textured[key] = new Material(shader);
        m.color = tint;
        m.mainTexture = Resources.Load<Texture2D>("Textures/" + name);
        m.mainTextureScale = Vector2.one * tiling;
        return m;
    }

    Transform Model(string name, Transform parent, Vector3 localPosition, float size)
    {
        if (atlas == null)
        {
            atlas = new Material(shader);
            atlas.color = Color.white;
            atlas.mainTexture = Resources.Load<Texture2D>("Models/citybits_texture");
        }
        var t = Instantiate(Resources.Load<GameObject>("Models/" + name)).transform;
        t.SetParent(parent, false);
        t.localPosition = localPosition;
        t.localScale = Vector3.one * size;
        foreach (var r in t.GetComponentsInChildren<Renderer>())
        {
            var list = r.sharedMaterials;
            for (int i = 0; i < list.Length; i++) list[i] = atlas;
            r.sharedMaterials = list;
        }
        return t;
    }

    // the front of each model looks along +z; face is the side of the block it looks out from
    void Building(char letter, Vector3 at, float face, bool waterTower)
    {
        const float size = 5.5f;
        at.y = 0.1f - 0.1f * size;   // the model starts slightly above its origin
        var t = Model("building_" + letter + "_withoutBase", models, at, size);
        t.rotation = Quaternion.LookRotation(Vector3.right * face);
        var renderers = t.GetComponentsInChildren<Renderer>();
        var bounds = renderers[0].bounds;
        foreach (var r in renderers) bounds.Encapsulate(r.bounds);
        var solid = new GameObject("Wall");
        solid.transform.SetParent(models, false);
        solid.transform.position = new Vector3(at.x, bounds.center.y, at.z);
        solid.AddComponent<BoxCollider>().size = new Vector3(7.1f, bounds.size.y, bounds.size.z);
        if (waterTower) Model("watertower", models, new Vector3(at.x, bounds.max.y - 0.2f, at.z), 4f);
    }
}
