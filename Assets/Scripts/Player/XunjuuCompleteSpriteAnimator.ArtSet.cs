using System;
using UnityEngine;

public sealed partial class XunjuuCompleteSpriteAnimator
{
    [Serializable] private class GripPoint { public float x, y; }
    [Serializable] private class ArtManifest
    {
        public int cellSize, ground, standingHeight;
        public GripPoint[] locomotionGrips, actionGrips, reactionGrips;
    }
    [Serializable] private class WalkManifest
    {
        public int framesPerView;
        public float cycleDistance;
        public GripPoint[] grips;
    }
    private bool artSetReady;
    private Sprite[] artWalk, artActions, artArmed, artJump, artReactions;
    public bool HasCoherentReactions => artReactions != null;
    private Sprite[] reviewedWalk;
    private float reviewedStride;
    public bool HasReviewedWalk => reviewedWalk != null;
    public string ReviewedWalkResourcePath { get; private set; }
    public string ArtResourceRoot { get; private set; }
    public float WalkCycleDistance => reviewedWalk != null ? reviewedStride : walkCycleDistance;
    private Material artMaterial;
    private XunjuuPlayerHitFeedback artHit;
    private float artPhase, artClock;
    private int artState = -1;
    private float artFoot;
    private MaterialPropertyBlock artProperties;
    public float BreathingAmount { get; private set; }
    public bool HasCoherentArtSet => artSetReady;
    public int ArtState => artState;
    public bool UsesBakedWeaponPose { get; private set; }
    public bool SuppressEquipmentSprite => UsesBakedWeaponPose || (artSetReady && (HandGripSprite==null || artState == 4 || artState == 3 && !playerController.IsSwordAnimationActive));
    // Both diagonal variants in the source face right. Mirror the authored
    // right-facing diagonals for leftward movement; the side views are distinct.
    // FacingIndex: S, SW, W, NW, N, NE, E, SE.
    private static readonly int[] LocomotionViews = { 0, 1, 2, 3, 4, 3, 6, 1 };
    private static readonly int[] ActionViews = { 0, 1, 2, 3, 4, 3, 2, 1 };

    private bool BuildArtSet()
    {
        const string legacyRoot = "Sprites/Player/Dyanatro20261029/";
        const string revisedRoot = "Sprites/Player/Dyanatro20261103Revision/";
        const string coherentRoot = "Sprites/Player/Dyanatro20261105Coherencia/";
        string root = coherentRoot;
        var walk = Resources.Load<Texture2D>(root + "Locomotion");
        var actions = Resources.Load<Texture2D>(root + "Actions");
        var data = Resources.Load<TextAsset>(root + "Frames");
        if (walk == null || actions == null || data == null)
        {
            root = revisedRoot;
            walk = Resources.Load<Texture2D>(root + "Locomotion");
            actions = Resources.Load<Texture2D>(root + "Actions");
            data = Resources.Load<TextAsset>(root + "Frames");
        }
        if (walk == null || actions == null || data == null)
        {
            root = legacyRoot;
            walk = Resources.Load<Texture2D>(root + "Locomotion");
            actions = Resources.Load<Texture2D>(root + "Actions");
            data = Resources.Load<TextAsset>(root + "Frames");
        }
        var shader = Shader.Find("Xunjuu/AtlasSprite");
        if (walk == null || actions == null || data == null || shader == null || spriteRenderer == null) return false;
        var info = JsonUtility.FromJson<ArtManifest>(data.text);
        if (info == null || info.cellSize != 128 || info.locomotionGrips?.Length != 64 || info.actionGrips?.Length != 30
            || walk.width != 1024 || walk.height != 1024 || actions.width != 768 || actions.height != 640) return false;
        ArtResourceRoot = root;
        float ppu = info.standingHeight / XunjuuWorldScale.PlayerLocalHeight;
        var hull = GetComponent<Collider>();
        float bottom = hull != null ? transform.InverseTransformPoint(new Vector3(transform.position.x, hull.bounds.min.y, transform.position.z)).y : -.5f;
        artFoot = bottom;
        artProperties = new MaterialPropertyBlock();
        artWalk = SliceArt(walk, 8, 8, ppu, info.ground - bottom * ppu, info.locomotionGrips);
        artActions = SliceArt(actions, 6, 5, ppu, info.ground - bottom * ppu, info.actionGrips);
        foreach (string walkRoot in new[] { root, revisedRoot, "Sprites/Player/Dyanatro20261103/", legacyRoot })
        {
            var walkCycle = Resources.Load<Texture2D>(walkRoot + "WalkCycle");
            var walkData = Resources.Load<TextAsset>(walkRoot + "WalkCycleData");
            if (walkCycle == null || walkData == null || walkCycle.width != 1024 || walkCycle.height != 640) continue;
            var cycle = JsonUtility.FromJson<WalkManifest>(walkData.text);
            if (cycle != null && cycle.framesPerView == 8 && cycle.grips?.Length == 40 && cycle.cycleDistance > .1f)
            {
                reviewedStride = cycle.cycleDistance;
                reviewedWalk = SliceArt(walkCycle, 8, 5, ppu, info.ground - bottom * ppu, cycle.grips);
                ReviewedWalkResourcePath = walkRoot + "WalkCycle";
                break;
            }
        }
        var reactions = Resources.Load<Texture2D>(root + "Reactions");
        if (reactions != null && reactions.width == 640 && reactions.height == 640 && info.reactionGrips?.Length == 25)
            artReactions = SliceArt(reactions, 5, 5, ppu, info.ground - bottom * ppu, info.reactionGrips);
        var armed = Resources.Load<Texture2D>(root + "Armed") ?? Resources.Load<Texture2D>(legacyRoot + "Armed");
        // A coherent set supplies its own jump/hurt/fall poses. Do not silently
        // load the old wardrobe for just those movements.
        var jumping = artReactions != null ? null : Resources.Load<Texture2D>(root + "Jump") ?? Resources.Load<Texture2D>(legacyRoot + "Jump");
        if (jumping != null && jumping.width == 640 && jumping.height == 512)
        {
            artJump = new Sprite[20];
            for (int i = 0; i < artJump.Length; i++)
            {
                artJump[i] = Sprite.Create(jumping, new Rect((i % 5) * 128, (3 - i / 5) * 128, 128, 128),
                    new Vector2(.5f, (info.ground - bottom * ppu) / 128), ppu, 0, SpriteMeshType.FullRect);
                artJump[i].name = "DYANATRO_Jump_" + i;
            }
        }
        if (armed != null && armed.width == 1024 && armed.height == 640)
        {
            artArmed = new Sprite[40];
            for (int i = 0; i < artArmed.Length; i++)
            {
                var rect = new Rect((i % 8) * 128, (4 - i / 8) * 128, 128, 128);
                artArmed[i] = Sprite.Create(armed, rect, new Vector2(.5f, (info.ground - bottom * ppu) / 128), ppu, 0, SpriteMeshType.FullRect);
                artArmed[i].name = "DYANATRO_Armed_" + i;
            }
        }
        artMaterial = new Material(shader) { name = "DYANATRO_Pixel_Coherente" };
        artMaterial.SetFloat("_KeyMode", 2); // Authored alpha, no color-key removal of clothing.
        artMaterial.SetFloat("_UseArtTexture", 1);
        artSetReady = true; HasSideWalkCorrection = true;
        return true;
    }

    private Sprite[] SliceArt(Texture2D texture, int columns, int rows, float ppu, float pivotY, GripPoint[] grips)
    {
        var frames = new Sprite[columns * rows];
        for (int i = 0; i < frames.Length; i++)
        {
            var rect = new Rect((i % columns) * 128, (rows - 1 - i / columns) * 128, 128, 128);
            var pivot = new Vector2(64, pivotY);
            frames[i] = Sprite.Create(texture, rect, pivot / 128f, ppu, 0, SpriteMeshType.FullRect);
            frames[i].name = "DYANATRO_" + texture.name + "_" + i;
            var grip = new Vector2(grips[i].x, 128 - grips[i].y);
            var handRect = new Rect(rect.x + grip.x - 4, rect.y + grip.y - 4, 8, 8);
            var foreground = Sprite.Create(texture, handRect, Vector2.one * .5f, ppu, 0, SpriteMeshType.FullRect);
            handPoses[frames[i]] = new HandPose { localGrip = (grip - pivot) / ppu, foreground = foreground };
        }
        return frames;
    }

    private void AnimateArtSet()
    {
        PrepareBreathingMeshes();
        if (Time.timeScale <= 0) { previousWorldPosition = transform.position; return; }
        if (artHit == null) artHit = GetComponent<XunjuuPlayerHitFeedback>();
        bool dead = playerController.IsDead(), attack = playerController.IsAttacking(), jump = playerController.IsJumping();
        var delta = transform.position - previousWorldPosition; previousWorldPosition = transform.position;
        float distance = new Vector2(delta.x, delta.z).magnitude;
        if (distance > 2) distance = 0;
        var direction = playerController.GetMoveDirection();
        float horizontalSpeed = body != null ? new Vector2(body.linearVelocity.x, body.linearVelocity.z).magnitude : 0;
        bool moving = (distance / Mathf.Max(Time.deltaTime, .001f) > .15f || horizontalSpeed > .15f)
            && direction.sqrMagnitude > .01f;
        if (!dead && !attack && direction.sqrMagnitude > .01f && Camera.main != null)
        {
            var yaw = Quaternion.Euler(0, Camera.main.transform.eulerAngles.y, 0);
            FacingIndex = DirectionIndex(new Vector2(Vector3.Dot(direction, yaw * Vector3.right), Vector3.Dot(direction, yaw * Vector3.forward)));
        }
        int state = dead ? 4 : attack ? 3 : jump ? 2 : artHit != null && artHit.IsReacting ? 5 : moving ? 1 : 0;
        if (state != artState) { artClock = 0; artState = state; }
        artClock += Time.deltaTime;
        int row = LocomotionViews[FacingIndex], frame = 0;
        bool action = state >= 2;
        bool mirror = FacingIndex == 1 || FacingIndex == 3;
        if (state == 1)
        {
            travelled += distance;
            artPhase = Mathf.Repeat(artPhase + distance / Mathf.Max(.1f, WalkCycleDistance), 1);
            frame = reviewedWalk != null ? Mathf.FloorToInt(artPhase * 8) : 2 + Mathf.FloorToInt(artPhase * 6);
        }
        else if (state == 0)
        {
            artPhase = 0;
            frame = 0; // Continuous, feet-anchored breathing replaces an idle-frame pop.
        }
        else if (state == 2) frame = 3;
        else if (state == 3)
        {
            float impact = playerController.VisualAttackImpactDelay;
            float recovery = Mathf.Min(playerController.VisualAttackDuration * .8f, impact + .12f);
            frame = artClock < impact ? 0 : artClock < recovery ? 1 : 2;
        }
        else if (state == 5) frame = 4;
        else if (state == 4) frame = artClock < .18f ? 4 : 5;
        if (action) { row = ActionViews[FacingIndex]; mirror = FacingIndex >= 1 && FacingIndex <= 3; }
        UsesBakedWeaponPose = artArmed != null && playerController.HasOrbitalWeapon() && !playerController.IsWeaponOrbiting
            && (state == 0 || (state == 1 && reviewedWalk == null) || (state == 2 && artJump != null) || (state == 3 && playerController.IsSwordAnimationActive));
        spriteRenderer.sharedMaterial = artMaterial;
        if (artReactions != null && (state == 2 || state == 4 || state == 5))
        {
            row = ActionViews[FacingIndex];
            mirror = FacingIndex >= 1 && FacingIndex <= 3;
            frame = state == 2 ? (body != null && body.linearVelocity.y > .1f ? 0 : 1)
                : state == 5 ? 2 : artClock < .12f ? 2 : artClock < .28f ? 3 : 4;
            spriteRenderer.sprite = artReactions[row * 5 + frame];
        }
        else if (state == 1 && reviewedWalk != null)
        {
            row = ActionViews[FacingIndex];
            mirror = FacingIndex >= 1 && FacingIndex <= 3;
            spriteRenderer.sprite = reviewedWalk[row * 8 + frame];
        }
        else if (state == 2 && artJump != null)
        {
            int jumpRow = (UsesBakedWeaponPose ? 2 : 0) + (body != null && body.linearVelocity.y > .1f ? 0 : 1);
            frame = jumpRow % 2;
            spriteRenderer.sprite = artJump[jumpRow * 5 + ActionViews[FacingIndex]];
        }
        else if (UsesBakedWeaponPose)
        {
            row = ActionViews[FacingIndex];
            mirror = FacingIndex >= 1 && FacingIndex <= 3;
            frame = state == 0 ? 0 : state == 1 ? 1 + Mathf.FloorToInt(artPhase * 4) : 5 + frame;
            spriteRenderer.sprite = artArmed[row * 8 + frame];
        }
        else spriteRenderer.sprite = action ? artActions[row * 6 + frame] : artWalk[row * 8 + frame];
        spriteRenderer.flipX = mirror;
        artMaterial.SetTexture("_ArtTexture", spriteRenderer.sprite.texture);
        activeFrame = frame;
        BreathingAmount = state == 0 && !XunjuuPresentationPreferences.ReducedMotion
            ? .009f * (1 - Mathf.Cos(artClock * (Mathf.PI * 2 / 3.2f))) : 0;
        spriteRenderer.GetPropertyBlock(artProperties);
        // GetPropertyBlock can retain the previous atlas binding. Refresh it after
        // assigning the sprite, otherwise Jump UVs sample fragments of the walk atlas.
        artProperties.SetTexture("_MainTex", spriteRenderer.sprite.texture);
        artProperties.SetFloat("_Breath", BreathingAmount);
        artProperties.SetFloat("_BreathBase", artFoot);
        artProperties.SetFloat("_BreathHeight", XunjuuWorldScale.PlayerLocalHeight);
        spriteRenderer.SetPropertyBlock(artProperties);
    }

    private void DestroyArtSet()
    {
        if (artWalk != null) foreach (var sprite in artWalk) if (sprite != null) Destroy(sprite);
        if (artActions != null) foreach (var sprite in artActions) if (sprite != null) Destroy(sprite);
        if (artArmed != null) foreach (var sprite in artArmed) if (sprite != null) Destroy(sprite);
        if (artJump != null) foreach (var sprite in artJump) if (sprite != null) Destroy(sprite);
        if (artReactions != null) foreach (var sprite in artReactions) if (sprite != null) Destroy(sprite);
        if (reviewedWalk != null) foreach (var sprite in reviewedWalk) if (sprite != null) Destroy(sprite);
        if (artMaterial != null) Destroy(artMaterial);
    }
}
