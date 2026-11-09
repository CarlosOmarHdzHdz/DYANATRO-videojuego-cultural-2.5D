using System;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class XunjuuWalkAnimationValidation
{
    const string Key = "Xunjuu.WalkAnimationValidation";
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    [InitializeOnLoadMethod]
    static void Subscribe() { EditorApplication.playModeStateChanged += Changed; }
    [MenuItem("Xunjuu/Validar animacion del protagonista")]
    public static void Run()
    {
        SessionState.SetBool(Key, true);
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        EditorApplication.EnterPlaymode();
    }
    static void Changed(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Key, false)) Test();
        if (state == PlayModeStateChange.EnteredEditMode && SessionState.GetBool(Key + ".done", false))
        {
            SessionState.SetBool(Key + ".done", false);
            if (Application.isBatchMode) EditorApplication.Exit(SessionState.GetInt(Key + ".code", 1));
        }
    }
    static async void Test()
    {
        int code = 1;
        bool previousReducedMotion = XunjuuPresentationPreferences.ReducedMotion;
        try
        {
            XunjuuPresentationPreferences.SetReducedMotion(false);
            await Task.Delay(1500);
            var player = UnityEngine.Object.FindFirstObjectByType<PlayerController>();
            var director = UnityEngine.Object.FindFirstObjectByType<DyanatroGameDirector>();
            if (director != null) { director.StopAllCoroutines(); director.enabled = false; }
            var motion = player.GetComponent<XunjuuCompleteSpriteAnimator>();
            Check(motion.HasCoherentArtSet, "New coherent unarmed art set not loaded");
            Check(motion.HasReviewedWalk, "Reviewed walk cycle not loaded");
            const string expectedRoot = "Sprites/Player/Dyanatro20261105Coherencia/";
            Check(motion.HasCoherentReactions, "Coherent reaction frames not loaded");
            Check(motion.ReviewedWalkResourcePath == expectedRoot + "WalkCycle", "Current walk was not selected");
            Check(motion.ArtResourceRoot == expectedRoot, "Current character skin was not selected");
            Check(Array.FindAll((Sprite[])typeof(XunjuuCompleteSpriteAnimator).GetField("artWalk", Private).GetValue(motion), s => s != null).Length == 6,
                "Superseded idle atlas columns were still instantiated");
            Check(Array.FindAll((Sprite[])typeof(XunjuuCompleteSpriteAnimator).GetField("artActions", Private).GetValue(motion), s => s != null).Length == 15,
                "Superseded action atlas columns were still instantiated");
            Directory.CreateDirectory("output/motion-skin-review-20261103");
            var referenceWalk = Resources.Load<Texture2D>(motion.ReviewedWalkResourcePath);
            Check(referenceWalk.filterMode == FilterMode.Point && referenceWalk.mipmapCount == 1, "Reference walk import blurs pixels");
            var referencePixels = referenceWalk.GetPixels32();
            var manifestText = Resources.Load<TextAsset>(motion.ArtResourceRoot + "WalkCycleData").text;
            var gripManifest = JsonUtility.FromJson<WalkGripManifest>(manifestText);
            Check(gripManifest.grips.Length == 40, "Missing walking palm landmarks");
            foreach (var g in gripManifest.grips)
                Check(g.y >= 65 && g.y <= 92 && g.x >= 18 && g.x <= 118, "Walking grip selected face or clothing instead of a hand");
            foreach (string name in new[] { "Locomotion", "WalkCycle", "Actions", "Reactions" })
            {
                var current = Resources.Load<Texture2D>(motion.ArtResourceRoot + name);
                Check(current != null && current.filterMode == FilterMode.Point && current.mipmapCount == 1, "Current skin not imported crisply: " + name);
                foreach (Color32 pixel in current.GetPixels32()) Check(pixel.a == 0 || pixel.a == 255, "Translucent current skin " + name);
            }
            foreach (Color32 pixel in referencePixels) Check(pixel.a == 0 || pixel.a == 255, "Reference walk has translucent pixels");
            for (int row = 0; row < 5; row++)
            {
                var poses = new System.Collections.Generic.HashSet<ulong>();
                for (int col = 0; col < 8; col++)
                {
                    ulong hash = 14695981039346656037UL;
                    for (int y = 0; y < 128; y++) for (int x = 0; x < 128; x++)
                    {
                        Color32 p = referencePixels[(row * 128 + y) * referenceWalk.width + col * 128 + x];
                        unchecked { hash = (hash ^ p.r) * 1099511628211UL; hash = (hash ^ p.g) * 1099511628211UL;
                            hash = (hash ^ p.b) * 1099511628211UL; hash = (hash ^ p.a) * 1099511628211UL; }
                    }
                    poses.Add(hash);
                }
                Check(poses.Count == 8, "Repeated reference pose in row " + row);
            }
            var firstHit=(Vector3)typeof(PlayerController).GetMethod("GetAttackCenter",Private).Invoke(player,new object[]{1f});
            Vector3 initialFacing=PlayerController.CameraRelativeMovement(0,-1,Camera.main.transform.eulerAngles.y);
            Check(Vector3.Dot(firstHit-player.transform.position-Vector3.up*.45f,initialFacing)>.99f,"First attack points away from the initial sprite");
            player.enabled = false; motion.enabled = false;
            var animator = player.GetComponent<Animator>(); if (animator != null) animator.enabled = false;
            var body = player.GetComponent<Rigidbody>(); body.isKinematic = true;
            var renderer = player.GetComponent<SpriteRenderer>();
            // Exercise the real FixedUpdate path while airborne in all directions.
            var airborne = typeof(PlayerController).GetField("isJumping", Private);
            var movementInput = typeof(PlayerController).GetField("moveInput", Private);
            var fixedUpdate = typeof(PlayerController).GetMethod("FixedUpdate", Private);
            body.isKinematic = false; body.useGravity = false;
            airborne.SetValue(player, true);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4;
                Vector3 input = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                movementInput.SetValue(player, input);
                body.linearVelocity = new Vector3(0, 3, 0);
                fixedUpdate.Invoke(player, null);
                Vector3 v = body.linearVelocity;
                Check(Vector3.Dot(new Vector3(v.x, 0, v.z), input) > 1f, "No air control in direction " + i);
                Check(Mathf.Abs(v.y - 3f) < .01f, "Air control changed vertical velocity");
            }
            airborne.SetValue(player, false); movementInput.SetValue(player, Vector3.zero);
            body.linearVelocity = Vector3.zero; body.isKinematic = true;
            var method = typeof(XunjuuCompleteSpriteAnimator).GetMethod("AnimateDirectional", Private);
            var sample = typeof(XunjuuCompleteSpriteAnimator).GetField("previousWorldPosition", Private);
            var phase = typeof(XunjuuCompleteSpriteAnimator).GetField("artPhase", Private);
            var direction = typeof(PlayerController).GetField("moveDirection", Private);
            Time.timeScale = 1;
            await Task.Delay(100);
            direction.SetValue(player, Vector3.right);
            sample.SetValue(motion, player.transform.position);
            phase.SetValue(motion, 0f);
            float stride = motion.WalkCycleDistance;
            var seen = new System.Collections.Generic.HashSet<int>();
            for (int i = 1; i <= 12; i++)
            {
                player.transform.position += Vector3.right * (stride / 12f + .0001f);
                method.Invoke(motion, null);
                Check(motion.ArtState == 1, "Movement must select walking");
                seen.Add(motion.ActiveFrame);
            }
            Check(seen.Count == 8, "All eight walking phases must play");
            var walkingTexture = renderer.sprite.texture;
            float ppu = renderer.sprite.pixelsPerUnit;
            method.Invoke(motion, null);
            Check(motion.ArtState == 0 && renderer.sprite.texture == walkingTexture, "Rest switched character artwork");
            Check(Mathf.Approximately(renderer.sprite.pixelsPerUnit, ppu), "Rest changed character scale");
            var resting = renderer.sprite;
            Time.timeScale = 0;
            player.transform.position += Vector3.forward;
            method.Invoke(motion, null);
            Check(renderer.sprite == resting, "Pause changed pose");
            Time.timeScale = 1;
            method.Invoke(motion, null);
            Check(motion.ArtState == 0 && Mathf.Approximately((float)phase.GetValue(motion), motion.ActiveFrame / 8f), "Pause reposition advanced stride");
            for (int i = 0; i < 8; i++)
            {
                float angle = i * 45f * Mathf.Deg2Rad;
                Check(XunjuuCompleteSpriteAnimator.DirectionIndex(new Vector2(-Mathf.Sin(angle), -Mathf.Cos(angle))) == i, "Direction mapping failed");
            }
            Directory.CreateDirectory("output/walk-animation-20261029");
            var facing = typeof(XunjuuCompleteSpriteAnimator).GetField("<FacingIndex>k__BackingField", Private);
            direction.SetValue(player, Vector3.zero);
            var attack = typeof(PlayerController).GetField("isAttacking", Private);
            var jump = typeof(PlayerController).GetField("isJumping", Private);
            var dead = typeof(PlayerController).GetField("isDead", Private);
            var clock = typeof(XunjuuCompleteSpriteAnimator).GetField("artClock", Private);
            var state = typeof(XunjuuCompleteSpriteAnimator).GetField("artState", Private);
            player.RemoveEquippedWeapon();
            await Task.Delay(30);
            // A rendered frame between physics ticks must hold the step, not reset it.
            body.isKinematic = false; body.useGravity = false;
            body.linearVelocity = Vector3.right * 5;
            direction.SetValue(player, Vector3.right);
            sample.SetValue(motion, player.transform.position);
            phase.SetValue(motion, .3f);
            method.Invoke(motion, null);
            Check(motion.ArtState == 1 && Mathf.Approximately((float)phase.GetValue(motion), .3f),
                "Walk restarted between physics ticks");
            body.linearVelocity = Vector3.zero; body.isKinematic = true;
            direction.SetValue(player, Vector3.zero); method.Invoke(motion, null);
            int[] expectedWalkRows = { 0, 1, 2, 3, 4, 3, 2, 1 };
            int[] expectedIdleFrames = { 4, 2, 2, 2, 0 };
            for (int angle = 0; angle < 8; angle++)
            {
                facing.SetValue(motion, angle);
                method.Invoke(motion, null);
                Check(renderer.sprite.name.EndsWith("_" + (expectedWalkRows[angle] * 8 + expectedIdleFrames[expectedWalkRows[angle]])),
                    "Unarmed facing selects the wrong authored view: " + angle);
                Check(renderer.flipX == (angle >= 1 && angle <= 3),
                    "Unarmed view points away from movement: " + angle);
                Check(renderer.sprite.texture == Resources.Load<Texture2D>(motion.ArtResourceRoot + "WalkCycle"), "Rest fell back to another skin");
                await CaptureRendered(player, "output/motion-skin-review-20261103/idle-" + angle + ".png");
                await CaptureRendered(player, "output/walk-animation-20261029/reposo-" + angle + ".png");
            }
            // Render every phase in every facing; inspect real output, not only state indices.
            Directory.CreateDirectory("output/walk-review-20261030");
            for (int angle = 0; angle < 8; angle++)
            {
                float radians = angle * 45 * Mathf.Deg2Rad;
                var yaw = Quaternion.Euler(0, Camera.main.transform.eulerAngles.y, 0);
                Vector3 walking = yaw * new Vector3(-Mathf.Sin(radians), 0, -Mathf.Cos(radians));
                direction.SetValue(player, walking);
                for (int step = 0; step < 8; step++)
                {
                    phase.SetValue(motion, (step + .1f) / 8f - .05f / stride);
                    player.transform.position += walking * .05f;
                    method.Invoke(motion, null);
                    Check(motion.ArtState == 1 && motion.ActiveFrame == step, "Walk phase was skipped");
                    Check(motion.FacingIndex == angle, "Walk faces away from displacement");
                    await CaptureRendered(player, "output/walk-review-20261030/walk-" + angle + "-" + step + ".png");
                }
            }
            direction.SetValue(player, Vector3.zero);
            var weaponPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Combat/Weapons/SwordFloating.prefab");
            Check(weaponPrefab != null, "Missing equipped weapon prefab");
            var weaponObject = UnityEngine.Object.Instantiate(weaponPrefab, player.transform);
            var pickup = weaponObject.GetComponent<SwordPickupItem>();
            if (pickup != null) UnityEngine.Object.DestroyImmediate(pickup);
            var floating = weaponObject.GetComponent<FloatingSword>();
            if (floating != null) UnityEngine.Object.DestroyImmediate(floating);
            foreach (var collider in weaponObject.GetComponentsInChildren<Collider>()) collider.enabled = false;
            var weapon = weaponObject.GetComponent<OrbitalWeapon>();
            weapon.Initialize(player.transform);
            player.SetOrbitalWeapon(weapon, false);
            weapon.enabled = false;
            var blade = weaponObject.GetComponent<SpriteRenderer>();
            var fingers = weaponObject.transform.Find("Macuahuitl_Mano_Sujecion").GetComponent<SpriteRenderer>();
            var applyGrip = typeof(OrbitalWeapon).GetMethod("ApplyHandGrip", Private);
            foreach (int angle in new[] { 0, 1, 2, 3, 4, 5, 6, 7 })
            {
                facing.SetValue(motion, angle);
                attack.SetValue(player, true);
                for (int stage = 0; stage < 3; stage++)
                {
                    state.SetValue(motion, 3);
                    float sampleTime = stage == 0 ? 0 : stage == 1 ? player.VisualAttackImpactDelay + .01f : player.VisualAttackDuration;
                    clock.SetValue(motion, sampleTime - Time.deltaTime);
                    method.Invoke(motion, null);
                    Check(motion.ActiveFrame == stage, "Attack stage timing failed: " + stage + " / " + motion.ActiveFrame + " clock=" + clock.GetValue(motion) + " scale=" + Time.timeScale);
                    Check(renderer.flipX == (angle >= 1 && angle <= 3), "Attack mirror mismatch");
                    Check(motion.HandGripSprite != null, "Missing hand registration");
                    Check(renderer.sprite.texture == Resources.Load<Texture2D>(motion.ArtResourceRoot + "Actions"), "Punch fell back to another skin");
                    applyGrip.Invoke(weapon, null);
                    Check(Vector3.Distance(blade.transform.position, motion.HandGripWorld) < .0001f, "Weapon detached from hand");
                    Check(Vector3.Distance(fingers.transform.position, motion.HandGripWorld) < .0001f, "Finger crop detached");
                    Check(fingers.flipX == renderer.flipX && fingers.sortingOrder > blade.sortingOrder, "Incorrect finger overlay");
                    Check(Mathf.Approximately(renderer.sprite.pixelsPerUnit, ppu), "Action changes pixel scale");
                    typeof(OrbitalWeapon).GetMethod("LateUpdate", Private).Invoke(weapon, null);
                    Check(!blade.enabled && !fingers.enabled, "Bare-hand punch displayed equipped weapon");
                    await CaptureRendered(player, "output/motion-skin-review-20261103/punch-" + angle + "-" + stage + ".png");
                }
                attack.SetValue(player, false);
                jump.SetValue(player, true); method.Invoke(motion, null);
                Check(motion.ArtState == 2 && motion.ActiveFrame == 1, "Jump descent pose failed");
                jump.SetValue(player, false);
            }
            // Armed poses keep the same body sheets and one separate weapon.
            var sword = typeof(PlayerController).GetField("swordAnimationActive", Private);
            var weaponTick = typeof(OrbitalWeapon).GetMethod("LateUpdate", Private);
            var weaponAttack = typeof(OrbitalWeapon).GetField("isAttacking", Private);
            var weaponProgress = typeof(OrbitalWeapon).GetField("directionalAttackProgress", Private);
            var equippedSprite = blade.sprite;
            var equippedHeight = equippedSprite.bounds.size.y;
            foreach (int angle in new[] { 0, 1, 2, 3, 4, 5, 6, 7 })
            {
                facing.SetValue(motion, angle); attack.SetValue(player, true); sword.SetValue(player, true);
                weaponAttack.SetValue(weapon, true);
                for (int stage = 0; stage < 3; stage++)
                {
                    state.SetValue(motion, 3);
                    float sampleTime = stage == 0 ? 0 : stage == 1 ? player.VisualAttackImpactDelay + .01f : player.VisualAttackDuration;
                    clock.SetValue(motion, sampleTime - Time.deltaTime);
                    method.Invoke(motion, null);
                    weaponProgress.SetValue(weapon, stage == 0 ? .1f : stage == 1 ? .5f : .9f);
                    weaponTick.Invoke(weapon, null);
                    Check(!motion.UsesBakedWeaponPose && motion.ActiveFrame == stage, "Armed strike changed body frame or weapon mode");
                    Check(renderer.sprite.texture == Resources.Load<Texture2D>(motion.ArtResourceRoot + "WalkCycle"), "Armed strike changed character design");
                    Check(Mathf.Approximately(renderer.sprite.pixelsPerUnit, ppu), "Armed strike changed character scale");
                    Check(blade.enabled && fingers.enabled && blade.sprite == equippedSprite, "Armed strike changed or hid the equipped weapon");
                    Check(Mathf.Approximately(blade.sprite.bounds.size.y, equippedHeight) && blade.transform.localScale == Vector3.one,
                        "Equipped weapon shrank during the strike");
                    Check(Vector3.Distance(blade.transform.position, motion.HandGripWorld) < .0001f, "Armed strike detached the weapon");
                    await CaptureRendered(player, "output/motion-skin-review-20261103/weapon-" + angle + "-" + stage + ".png");
                }
                if (angle == 0)
                {
                    state.SetValue(motion, 3);
                    clock.SetValue(motion, player.VisualAttackImpactDelay + .01f - Time.deltaTime);
                    method.Invoke(motion, null);
                    var trail = weapon.GetComponentInChildren<LineRenderer>(true);
                    Check(trail != null, "Armed swing has no blade-tip trail");
                    // The earlier pose samples used artificial progress jumps.
                    // A real attack clears its trail before starting a new arc.
                    typeof(OrbitalWeapon).GetField("swingTrailCount", Private).SetValue(weapon, 0);
                    trail.positionCount = 0;
                    Quaternion firstSwingRotation = Quaternion.identity;
                    foreach (float progress in new[] { .14f, .19f, .24f, .29f, .34f, .39f, .44f, .49f })
                    {
                        weaponProgress.SetValue(weapon, progress);
                        weaponTick.Invoke(weapon, null);
                        if (progress == .14f) firstSwingRotation = blade.transform.rotation;
                        await Task.Delay(18);
                    }
                    weaponTick.Invoke(weapon, null);
                    Check(Quaternion.Angle(firstSwingRotation, blade.transform.rotation) > 90f,
                        "Armed swing does not sweep through a visible arc");
                    Check(trail.positionCount >= 2, "Blade-tip trail did not follow the swing");
                    var echo = player.transform.Find("Macuahuitl_Rastro_1").GetComponent<SpriteRenderer>();
                    Check(echo.enabled && echo.sprite == equippedSprite && echo.color.a < .25f,
                        "Armed swing lost its short, matching-weapon afterimage");
                    await CaptureRendered(player, "output/motion-skin-review-20261103/weapon-echo-0.png");
                }
                weaponAttack.SetValue(weapon, false);
                attack.SetValue(player, false); sword.SetValue(player, false);
                jump.SetValue(player, true); method.Invoke(motion, null); weaponTick.Invoke(weapon, null);
                if (motion.HasCoherentReactions)
                {
                    Check(motion.ArtState == 2 && !motion.UsesBakedWeaponPose && blade.enabled, "Coherent jump lost its held weapon");
                    Check(Vector3.Distance(blade.transform.position,motion.HandGripWorld)<.0001f,"Jumping weapon detached from the new palm");
                }
                else Check(motion.ArtState == 2 && motion.UsesBakedWeaponPose && !blade.enabled, "Armed jump duplicated weapon");
                if (angle == 6) await CaptureRendered(player, "output/walk-animation-20261029/salto-con-arma.png");
                jump.SetValue(player, false);
            }
            direction.SetValue(player, Vector3.right); phase.SetValue(motion, 0f);
            seen.Clear();
            for (int i = 0; i < 8; i++)
            {
                player.transform.position += Vector3.right * (stride / 8 + .0001f);
                method.Invoke(motion, null); weaponTick.Invoke(weapon, null);
                Check(!motion.UsesBakedWeaponPose && blade.enabled, "Armed walk should use the reviewed legs and attached weapon");
                Check(Vector3.Distance(blade.transform.position, motion.HandGripWorld) < .0001f, "Weapon detached during reviewed walk");
                seen.Add(motion.ActiveFrame);
                await CaptureRendered(player, "output/walk-review-20261030/armed-" + i + ".png");
            }
            Check(seen.Count == 8, "Armed walk must cycle through eight phases");
            for (int angle = 0; angle < 8; angle++)
            {
                float radians = angle * 45 * Mathf.Deg2Rad;
                var yaw = Quaternion.Euler(0, Camera.main.transform.eulerAngles.y, 0);
                Vector3 walking = yaw * new Vector3(-Mathf.Sin(radians), 0, -Mathf.Cos(radians));
                direction.SetValue(player, walking);
                for (int step = 0; step < 8; step++)
                {
                    phase.SetValue(motion, (step + .1f) / 8f - .05f / stride);
                    player.transform.position += walking * .05f;
                    method.Invoke(motion, null); weaponTick.Invoke(weapon, null);
                    Check(!motion.UsesBakedWeaponPose && blade.enabled, "Walking equipment disappeared");
                    Check(Vector3.Distance(blade.transform.position, motion.HandGripWorld) < .0001f, "Walking equipment detached");
                    await CaptureRendered(player, "output/motion-skin-review-20261103/walk-armed-" + angle + "-" + step + ".png");
                }
            }
            // End the orbit after the animator has selected an unarmed jump pose.
            jump.SetValue(player,true);
            typeof(OrbitalWeapon).GetField("isOrbiting",Private).SetValue(weapon,true);
            typeof(OrbitalWeapon).GetField("orbitalTimer",Private).SetValue(weapon,0f);
            method.Invoke(motion,null);weaponTick.Invoke(weapon,null);
            Check(!weapon.IsOrbiting() && (!blade.enabled || motion.HasCoherentReactions && Vector3.Distance(blade.transform.position,motion.HandGripWorld)<.0001f),
                "Orbit end flashed the weapon at the body origin");
            jump.SetValue(player,false);
            direction.SetValue(player, Vector3.zero);
            Directory.CreateDirectory("output/breathing-review-20261103");
            var breathePoint = typeof(XunjuuCompleteSpriteAnimator).GetMethod("BreathingPoint", Private);
            float feetY = (float)typeof(XunjuuCompleteSpriteAnimator).GetField("artFoot", Private).GetValue(motion);
            foreach (bool armed in new[] { true, false })
            {
                if (!armed) { player.SetOrbitalWeapon(null, false); weaponObject.SetActive(false); }
                state.SetValue(motion, 0); clock.SetValue(motion, 1.6f - Time.deltaTime);
                var position = player.transform.position; var scale = player.transform.localScale;
                method.Invoke(motion, null);
                Check(motion.BreathingAmount > .017f, "Localized idle breathing missing");
                Check(renderer.sprite.vertices.Length == 85, "Idle pose needs a subdivided breathing mesh");
                var propertiesAtPeak = new MaterialPropertyBlock(); renderer.GetPropertyBlock(propertiesAtPeak);
                Check(Mathf.Abs(propertiesAtPeak.GetFloat("_Breath") - motion.BreathingAmount) < .00001f, "Breathing shader is stale");
                foreach (Vector2 point in new[] { new Vector2(-.1f, feetY), new Vector2(.1f, feetY + .25f) })
                    Check(Vector2.Distance((Vector2)breathePoint.Invoke(motion, new object[] { point }), point) < .00001f, "Breathing moved feet or lower legs");
                Vector2 chest = new Vector2(.15f, feetY + XunjuuWorldScale.PlayerLocalHeight * .65f);
                Vector2 inhaled = (Vector2)breathePoint.Invoke(motion, new object[] { chest });
                Check(inhaled.y > chest.y + .01f && inhaled.x > chest.x, "Chest does not rise and expand");
                if (motion.HasCoherentReactions)
                {
                    Check(!motion.UsesBakedWeaponPose && renderer.sprite.texture == Resources.Load<Texture2D>(motion.ArtResourceRoot + "WalkCycle"),
                        "Equipping changed the idle character design");
                    if (armed) { weaponTick.Invoke(weapon, null); Check(blade.enabled && blade.sprite == equippedSprite,
                        "Equipped idle weapon changed size or disappeared"); }
                }
                else Check(motion.UsesBakedWeaponPose == armed, "Incorrect legacy armed idle state");
                Check(player.transform.position == position && player.transform.localScale == scale, "Breathing moved physics body");
                Time.timeScale = 0; float breath = motion.BreathingAmount; method.Invoke(motion, null);
                Check(motion.BreathingAmount == breath, "Breathing advanced in pause"); Time.timeScale = 1;
                XunjuuPresentationPreferences.SetReducedMotion(true); method.Invoke(motion, null);
                Check(motion.BreathingAmount == 0, "Reduced motion must suppress breathing");
                XunjuuPresentationPreferences.SetReducedMotion(false);
                foreach (int angle in new[] { 0, 4, 6 })
                {
                    facing.SetValue(motion, angle);
                    for (int beat = 0; beat < 16; beat++)
                    {
                        state.SetValue(motion, 0); clock.SetValue(motion, beat * .2f - Time.deltaTime);
                        method.Invoke(motion, null); if (armed) weaponTick.Invoke(weapon, null);
                        Check(renderer.sprite.vertices.Length == 85, "Missing idle mesh in facing " + angle);
                        await CaptureRendered(player, "output/breathing-review-20261103/" + (armed ? "armado" : "sin-arma") + "-" + angle + "-" + beat + ".png");
                    }
                }
                body.isKinematic = false; body.useGravity = false;
                for (int angle = 0; angle < 8; angle++)
                {
                    facing.SetValue(motion, angle); jump.SetValue(player, true);
                    foreach (float vertical in new[] { 3f, -3f })
                    {
                        body.linearVelocity = Vector3.up * vertical;
                        method.Invoke(motion, null); if (armed) weaponTick.Invoke(weapon, null);
                        Check(motion.ArtState == 2 && motion.ActiveFrame == (vertical > 0 ? 0 : 1), "Ascent/descent selection failed");
                        var properties = new MaterialPropertyBlock(); renderer.GetPropertyBlock(properties);
                        Check(properties.GetTexture("_MainTex") == renderer.sprite.texture, "Stale atlas texture while jumping");
                        if (motion.HasCoherentReactions)
                            Check(!motion.UsesBakedWeaponPose && (armed ? blade.enabled : !weaponObject.activeSelf), "Coherent jumping equipment mismatch");
                        else Check(motion.UsesBakedWeaponPose == armed && (!blade.enabled || !weaponObject.activeSelf), "Jump equipment mismatch");
                        if (angle == 6) await CaptureRendered(player, "output/walk-animation-20261029/salto-" + (armed ? "armado" : "sin-arma") + (vertical > 0 ? "-sube.png" : "-baja.png"));
                    }
                    jump.SetValue(player, false);
                }
                body.linearVelocity = Vector3.zero; body.isKinematic = true;
            }
            if (motion.HasCoherentReactions)
            {
                Directory.CreateDirectory("output/coherent-reactions-20261105");
                var reactions = Resources.Load<Texture2D>(motion.ArtResourceRoot + "Reactions");
                Check(reactions != null && reactions.width == 640 && reactions.height == 640, "Missing coherent reaction atlas");
                Check(reactions.filterMode == FilterMode.Point && reactions.mipmapCount == 1, "Reaction sprites are blurred");
                foreach (Color32 pixel in reactions.GetPixels32()) Check(pixel.a == 0 || pixel.a == 255, "Translucent reaction clothing");
                var reactionHit = player.GetComponent<XunjuuPlayerHitFeedback>();
                bool hitEnabled = reactionHit.enabled;
                reactionHit.enabled = false;
                var elapsed = typeof(XunjuuPlayerHitFeedback).GetField("elapsed", Private);
                direction.SetValue(player, Vector3.zero); attack.SetValue(player, false); sword.SetValue(player, false);
                body.isKinematic = false; body.useGravity = false;
                foreach (bool armed in new[] { false, true })
                {
                    weaponObject.SetActive(armed);
                    for (int angle = 0; angle < 8; angle++) for (int pose = 0; pose < 5; pose++)
                    {
                        facing.SetValue(motion, angle);
                        jump.SetValue(player, pose < 2); dead.SetValue(player, pose >= 3);
                        elapsed.SetValue(reactionHit, pose == 2 ? .1f : 1f);
                        body.linearVelocity = pose == 0 ? Vector3.up * 3 : pose == 1 ? Vector3.down * 3 : Vector3.zero;
                        state.SetValue(motion, pose < 2 ? 2 : pose == 2 ? 5 : 4);
                        clock.SetValue(motion, (pose == 3 ? .18f : pose == 4 ? .4f : 0f) - Time.deltaTime);
                        method.Invoke(motion, null); weaponTick.Invoke(weapon, null);
                        Check(renderer.sprite.texture == reactions && motion.ActiveFrame == pose, "Reaction fell back to a different skin or phase");
                        Check(renderer.flipX == (angle >= 1 && angle <= 3), "Reaction facing is mirrored incorrectly");
                        Check(Mathf.Approximately(renderer.sprite.pixelsPerUnit, ppu), "Reaction changes character scale");
                        Check(motion.BreathingAmount == 0, "Idle breathing deforms airborne or fallen poses");
                        if (armed && pose < 3)
                            Check(blade.enabled && Vector3.Distance(blade.transform.position,motion.HandGripWorld)<.0001f, "Reaction equipment lost its palm attachment");
                        if (pose >= 3) Check(!blade.enabled && !fingers.enabled, "Fallen character displays floating equipment");
                        await CaptureRendered(player,"output/coherent-reactions-20261105/"+(armed?"armed":"unarmed")+"-"+angle+"-"+pose+".png");
                    }
                }
                dead.SetValue(player,false); jump.SetValue(player,false); elapsed.SetValue(reactionHit,1f);
                body.linearVelocity=Vector3.zero;body.isKinematic=true;
                reactionHit.enabled=hitEnabled;
                File.WriteAllText("output/coherent-reactions-20261105/result.txt","PASS: 25 coherent poses; 8 facings; unarmed/armed ascent, descent, hurt and two fall phases; consistent pixel scale and opaque alpha; attached equipment; no equipment while fallen.\n");
            }
            UnityEngine.Object.DestroyImmediate(weaponObject);
            var anchor = renderer.bounds.center + (Camera.main != null ? Camera.main.transform.right : Vector3.right) * .35f;
            XunjuuCombatImpactFeedback.Emit(player, anchor, false, true);
            var effects = player.GetComponent<XunjuuCombatImpactFeedback>();
            Check(effects.PunchBursts == 1 && effects.ActiveParticles > 0, "Punch impact particles missing");
            foreach (var particles in effects.GetComponentsInChildren<ParticleSystem>()) particles.Simulate(.06f, false, false);
            await CaptureRendered(player, "output/walk-animation-20261029/particulas-puno.png");
            XunjuuCombatImpactFeedback.Emit(player, anchor, true, true);
            Check(effects.WeaponBursts == 1, "Weapon impact particles missing");
            foreach (var particles in effects.GetComponentsInChildren<ParticleSystem>()) particles.Simulate(.06f, false, false);
            await CaptureRendered(player, "output/walk-animation-20261029/particulas-arma.png");
            Time.timeScale = 0; XunjuuCombatImpactFeedback.Emit(player, anchor, true, true);
            Check(effects.WeaponBursts == 1, "Impact emitted while paused"); Time.timeScale = 1;
            for (int i = 0; i < 40; i++) XunjuuCombatImpactFeedback.Emit(player, anchor, true, true);
            Check(effects.ActiveParticles <= 256, "Particle budget exceeded");
            facing.SetValue(motion, 6);
            var hit = player.GetComponent<XunjuuPlayerHitFeedback>();
            hit.PlayHit(10, 100); method.Invoke(motion, null);
            Check(motion.ArtState == 5 && motion.ActiveFrame == (motion.HasCoherentReactions ? 2 : 4), "Hurt pose failed");
            dead.SetValue(player, true); method.Invoke(motion, null);
            clock.SetValue(motion, .4f); method.Invoke(motion, null);
            Check(motion.ArtState == 4 && motion.ActiveFrame == (motion.HasCoherentReactions ? 4 : 5), "Defeat pose failed");
            await CaptureRendered(player, "output/walk-animation-20261029/derrota.png");
            dead.SetValue(player, false);
            File.WriteAllText("output/breathing-review-20261103/result.txt", "PASS: new reference atlas selected; 40 distinct poses; eight facings rendered; distance-driven walk; armed grip; unarmed/armed attacks and jump; binary alpha; localized chest/shoulder breathing with grounded feet; shader and hand alignment; fixed physics root; pause and reduced motion; bounded particles; hurt and defeat.\n");
            File.WriteAllText("output/motion-skin-review-20261103/result.txt", "PASS: current walking/rest/action/reaction body sheets active; separate macuahuitl keeps one sprite and world scale through idle, walking, jumping and attacks; 40 distinct walking frames; all eight directions; grip follows hands; pause and breathing unchanged; visual transitions captured for all facings when graphics are available.\n");
            Debug.Log("[WALK ANIMATION PASS]"); code = 0;
        }
        catch (Exception ex) { Debug.LogException(ex); }
        finally
        {
            Time.timeScale = 1; SessionState.SetBool(Key, false);
            XunjuuPresentationPreferences.SetReducedMotion(previousReducedMotion);
            SessionState.SetInt(Key + ".code", code); SessionState.SetBool(Key + ".done", true);
            EditorApplication.ExitPlaymode();
        }
    }
    static async Task CaptureRendered(PlayerController player, string path)
    {
        // SpriteRenderer flushes its per-renderer atlas binding on the next frame.
        // A sequence of Camera.Render calls inside one test frame can show stale textures.
        int frame = Time.frameCount;
        await Task.Delay(60);
        while (Time.frameCount == frame) await Task.Delay(15);
        // Headless batch mode has no render device; Camera.Render can crash the
        // editor after repeated captures. Preserve the frame delay for state checks.
        if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
        typeof(XunjuuPresentationCombatChecks).GetMethod("CapturePlayer", BindingFlags.Static | BindingFlags.NonPublic)
            .Invoke(null, new object[] { player, path });
    }
    static void Check(bool ok, string message) { if (!ok) throw new Exception(message); }
    [Serializable] private class WalkGrip { public float x, y; }
    [Serializable] private class WalkGripManifest { public WalkGrip[] grips; }
}
