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
    private Sprite[] artWalk, artActions, artReactions;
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
    public bool UsesBakedWeaponPose => artSetReady && artState == 3 && HasAuthoredSwordAttack
        && playerController != null && playerController.IsSwordAnimationActive;
    public bool SuppressEquipmentSprite => artSetReady && (UsesBakedWeaponPose || HandGripSprite == null
        || artState == 4 || artState == 3 && !playerController.IsSwordAnimationActive);
    // Both diagonal variants in the source face right. Mirror the authored
    // right-facing diagonals for leftward movement; the side views are distinct.
    // FacingIndex: S, SW, W, NW, N, NE, E, SE.
    private static readonly int[] LocomotionViews = { 0, 1, 2, 3, 4, 3, 6, 1 };
    private static readonly int[] ActionViews = { 0, 1, 2, 3, 4, 3, 2, 1 };
    // Hold a grounded pose from the actual walking atlas. Switching to the
    // older Locomotion/Actions artwork changed the face, vest and bag on stop.
    private static readonly int[] IdleWalkFrames = { 4, 2, 2, 2, 0 };

    private bool BuildArtSet()
    {
        const string coherentRoot = "Sprites/Player/Dyanatro20261105Coherencia/";
        var walk = Resources.Load<Texture2D>(coherentRoot + "Locomotion");
        var actions = Resources.Load<Texture2D>(coherentRoot + "Actions");
        var reactions = Resources.Load<Texture2D>(coherentRoot + "Reactions");
        var walkCycle = Resources.Load<Texture2D>(coherentRoot + "WalkCycle");
        var data = Resources.Load<TextAsset>(coherentRoot + "Frames");
        var cycleData = Resources.Load<TextAsset>(coherentRoot + "WalkCycleData");
        var shader = Shader.Find("Xunjuu/AtlasSprite");
        if (walk == null || actions == null || reactions == null || walkCycle == null || data == null || cycleData == null
            || shader == null || spriteRenderer == null) return false;
        var info = JsonUtility.FromJson<ArtManifest>(data.text);
        var cycle = JsonUtility.FromJson<WalkManifest>(cycleData.text);
        if (info == null || info.cellSize != 128 || info.locomotionGrips?.Length != 64 || info.actionGrips?.Length != 30
            || info.reactionGrips?.Length != 25 || walk.width != 1024 || walk.height != 1024
            || actions.width != 768 || actions.height != 640 || reactions.width != 640 || reactions.height != 640
            || walkCycle.width != 1024 || walkCycle.height != 640 || cycle == null || cycle.framesPerView != 8
            || cycle.grips?.Length != 40 || cycle.cycleDistance <= .1f) return false;
        ArtResourceRoot = coherentRoot;
        float ppu = info.standingHeight / XunjuuWorldScale.PlayerLocalHeight;
        var hull = GetComponent<Collider>();
        float bottom = hull != null ? transform.InverseTransformPoint(new Vector3(transform.position.x, hull.bounds.min.y, transform.position.z)).y : -.5f;
        artFoot = bottom;
        artProperties = new MaterialPropertyBlock();
        artWalk = SliceArt(walk, 8, 8, ppu, info.ground - bottom * ppu, info.locomotionGrips, 1, 0b0101_1111);
        artActions = SliceArt(actions, 6, 5, ppu, info.ground - bottom * ppu, info.actionGrips, 3);
        reviewedStride = cycle.cycleDistance;
        reviewedWalk = SliceArt(walkCycle, 8, 5, ppu, info.ground - bottom * ppu, cycle.grips, 8);
        ReviewedWalkResourcePath = coherentRoot + "WalkCycle";
        artReactions = SliceArt(reactions, 5, 5, ppu, info.ground - bottom * ppu, info.reactionGrips, 5);
        BuildSwordAttackArt(bottom);
        artMaterial = new Material(shader) { name = "DYANATRO_Pixel_Coherente" };
        artMaterial.SetFloat("_KeyMode", 2); // Authored alpha, no color-key removal of clothing.
        artMaterial.SetFloat("_UseArtTexture", 1);
        artSetReady = true; HasSideWalkCorrection = true;
        return true;
    }

    private Sprite[] SliceArt(Texture2D texture, int columns, int rows, float ppu, float pivotY, GripPoint[] grips, int activeColumns, int activeRows = -1)
    {
        var frames = new Sprite[columns * rows];
        for (int i = 0; i < frames.Length; i++)
        {
            // The remaining columns of Locomotion and Actions are superseded
            // by the reviewed walk and reaction sheets; do not create sprites.
            if (i % columns >= activeColumns || (activeRows & (1 << (i / columns))) == 0) continue;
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
        bool mirror = FacingIndex == 1 || FacingIndex == 3;
        if (state == 1)
        {
            travelled += distance;
            artPhase = Mathf.Repeat(artPhase + distance / Mathf.Max(.1f, WalkCycleDistance), 1);
            frame = Mathf.FloorToInt(artPhase * 8);
        }
        else if (state == 0)
        {
            frame = IdleWalkFrames[ActionViews[FacingIndex]];
            artPhase = frame / 8f;
        }
        else if (state == 2) frame = 3;
        else if (state == 3)
        {
            float impact = playerController.VisualAttackImpactDelay;
            if (playerController.IsSwordAnimationActive && HasAuthoredSwordAttack)
                frame = SwordPoseAt(artClock, impact, playerController.VisualAttackDuration);
            else
            {
                float recovery = Mathf.Min(playerController.VisualAttackDuration * .8f, impact + .12f);
                frame = artClock < impact ? 0 : artClock < recovery ? 1 : 2;
            }
        }
        else if (state == 5) frame = 4;
        else if (state == 4) frame = artClock < .18f ? 4 : 5;
        if (state == 3) { row = ActionViews[FacingIndex]; mirror = FacingIndex >= 1 && FacingIndex <= 3; }
        spriteRenderer.sharedMaterial = artMaterial;
        if (state == 2 || state == 4 || state == 5)
        {
            row = ActionViews[FacingIndex];
            mirror = FacingIndex >= 1 && FacingIndex <= 3;
            frame = state == 2 ? (body != null && body.linearVelocity.y > .1f ? 0 : 1)
                : state == 5 ? 2 : artClock < .12f ? 2 : artClock < .28f ? 3 : 4;
            spriteRenderer.sprite = artReactions[row * 5 + frame];
        }
        else if (UsesBakedWeaponPose)
            spriteRenderer.sprite = authoredSwordAttacks[row * 6 + frame];
        else if (state == 1 || state == 0 || state == 3 && playerController.IsSwordAnimationActive)
        {
            row = ActionViews[FacingIndex];
            mirror = FacingIndex >= 1 && FacingIndex <= 3;
            int pose = state == 3 ? (frame == 1 ? 3 : IdleWalkFrames[row]) : frame;
            spriteRenderer.sprite = reviewedWalk[row * 8 + pose];
        }
        else spriteRenderer.sprite = artActions[row * 6 + frame];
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
        if (artReactions != null) foreach (var sprite in artReactions) if (sprite != null) Destroy(sprite);
        if (reviewedWalk != null) foreach (var sprite in reviewedWalk) if (sprite != null) Destroy(sprite);
        if (authoredSwordAttacks != null) foreach (var sprite in authoredSwordAttacks) if (sprite != null) Destroy(sprite);
        if (artMaterial != null) Destroy(artMaterial);
    }
}
