using UnityEngine;

public sealed partial class XunjuuCompleteSpriteAnimator
{
    public const string SwordAttackResourceRoot = "Sprites/Player/Dyanatro20261109Attacks/";

    // Front, front diagonal, side, back diagonal, back. The images are original
    // six-pose attacks with the macuahuitl drawn in the hand, not walking poses.
    private static readonly string[] SwordSheetNames =
    {
        "AttackFront", "AttackFrontDiagonal", "AttackSide", "AttackBackDiagonal", "AttackBack"
    };

    // Generated silhouettes do not sit on a perfectly uniform 362 px grid.
    // These dividers follow the transparent gutters, so no blade is cut off.
    private static readonly int[][] SwordDividers =
    {
        new[] { 0, 386, 712, 1036, 1444, 1745, 2172 },
        new[] { 0, 330, 697, 1025, 1451, 1821, 2172 },
        new[] { 0, 355, 661, 1022, 1454, 1810, 2172 },
        new[] { 0, 362, 724, 1086, 1448, 1810, 2172 },
        new[] { 0, 382, 717, 1016, 1406, 1824, 2172 }
    };

    // Pelvis centers and ground line measured on the authored images. Keeping
    // these anchors independent of the sword tip prevents the body from jumping.
    private static readonly int[][] SwordBodyCenters =
    {
        new[] { 231, 572, 885, 1182, 1568, 1956 },
        new[] { 173, 553, 888, 1224, 1602, 1981 },
        new[] { 150, 532, 863, 1175, 1566, 1934 },
        new[] { 217, 541, 887, 1227, 1594, 1953 },
        new[] { 182, 545, 863, 1207, 1594, 1962 }
    };
    private static readonly int[] SwordFeetFromTop = { 617, 617, 596, 548, 616 };
    private static readonly int[] SwordStandingPixels = { 419, 410, 353, 322, 437 };

    private Sprite[] authoredSwordAttacks;
    public bool HasAuthoredSwordAttack => authoredSwordAttacks != null;

    private void BuildSwordAttackArt(float localFoot)
    {
        var frames = new Sprite[5 * 6];
        for (int view = 0; view < SwordSheetNames.Length; view++)
        {
            Texture2D texture = Resources.Load<Texture2D>(SwordAttackResourceRoot + SwordSheetNames[view]);
            if (texture == null || texture.width != 2172 || texture.height != 724)
            {
                Debug.LogError("Falta la hoja de ataque del protagonista: " + SwordSheetNames[view]);
                foreach (Sprite frame in frames) if (frame != null) Destroy(frame);
                return;
            }

            float ppu = SwordStandingPixels[view] / XunjuuWorldScale.PlayerLocalHeight;
            float pivotY = texture.height - SwordFeetFromTop[view] - localFoot * ppu;
            for (int pose = 0; pose < 6; pose++)
            {
                int left = SwordDividers[view][pose];
                int right = SwordDividers[view][pose + 1];
                Rect rect = new Rect(left, 0, right - left, texture.height);
                Vector2 pivot = new Vector2((SwordBodyCenters[view][pose] - left) / rect.width,
                    pivotY / rect.height);
                Sprite frame = Sprite.Create(texture, rect, pivot, ppu, 0, SpriteMeshType.FullRect);
                frame.name = "DYANATRO_Sword_" + view + "_" + pose;
                frames[view * 6 + pose] = frame;
            }
        }
        authoredSwordAttacks = frames;
    }

    private static int SwordPoseAt(float clock, float impact, float duration)
    {
        if (clock < Mathf.Max(.03f, impact * .24f)) return 0;
        if (clock < impact * .62f) return 1;
        if (clock < impact) return 2;
        if (clock < impact + Mathf.Min(.07f, duration * .16f)) return 3;
        if (clock < duration * .76f) return 4;
        return 5;
    }
}
