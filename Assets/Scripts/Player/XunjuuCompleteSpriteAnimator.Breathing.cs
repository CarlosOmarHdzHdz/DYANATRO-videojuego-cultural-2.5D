using UnityEngine;

public sealed partial class XunjuuCompleteSpriteAnimator
{
    private bool breathingMeshesReady;
    private void PrepareBreathingMeshes()
    {
        if (breathingMeshesReady) return;
        // OverrideGeometry must run in the player loop, not in Awake's load phase.
        if (artWalk != null) for (int i = 0; i < artWalk.Length; i += 8) BuildBreathingMesh(artWalk[i]);
        if (artArmed != null) for (int i = 0; i < artArmed.Length; i += 8) BuildBreathingMesh(artArmed[i]);
        breathingMeshesReady = true;
    }
    // A small mesh lets the shader move the torso without stretching the legs.
    // Created once for the thirteen idle poses; no per-frame geometry allocations.
    private static void BuildBreathingMesh(Sprite sprite)
    {
        const int columns = 4, rows = 16;
        var vertices = new Vector2[(columns + 1) * (rows + 1)];
        var triangles = new ushort[columns * rows * 6];
        Vector2 size = sprite.rect.size;
        for (int y = 0; y <= rows; y++)
            for (int x = 0; x <= columns; x++)
                vertices[y * (columns + 1) + x] = new Vector2(
                    size.x * x / columns, size.y * y / rows);
        int index = 0;
        for (int y = 0; y < rows; y++)
            for (int x = 0; x < columns; x++)
            {
                ushort a = (ushort)(y * (columns + 1) + x), b = (ushort)(a + 1);
                ushort c = (ushort)(a + columns + 1), d = (ushort)(c + 1);
                triangles[index++] = a; triangles[index++] = c; triangles[index++] = b;
                triangles[index++] = b; triangles[index++] = c; triangles[index++] = d;
            }
        sprite.OverrideGeometry(vertices, triangles);
    }

    // Same deformation as AtlasSprite's vertex shader, including flipped poses.
    // Equipment landmarks must follow the rendered hand, never the physics root.
    private Vector2 BreathingPoint(Vector2 point)
    {
        float height = XunjuuWorldScale.PlayerLocalHeight;
        float h = Mathf.Clamp01((point.y - artFoot) / height);
        float lift = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.30f, .88f, h));
        float chest = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.32f, .58f, h))
            * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.73f, .95f, h)));
        point.y += BreathingAmount * height * lift;
        point.x *= 1 + BreathingAmount * .65f * chest;
        return point;
    }
}
