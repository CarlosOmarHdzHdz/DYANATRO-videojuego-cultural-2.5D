using UnityEngine;

// Two bounded emitters reused for every attack; no GameObject per particle/hit.
[DisallowMultipleComponent]
public sealed class XunjuuCombatImpactFeedback : MonoBehaviour
{
    private ParticleSystem punch, weapon;
    private Material material;
    public int PunchBursts { get; private set; }
    public int WeaponBursts { get; private set; }
    public int ActiveParticles => (punch != null ? punch.particleCount : 0) + (weapon != null ? weapon.particleCount : 0);

    public static void Emit(PlayerController owner, Vector3 position, bool armed, bool contact)
    {
        if (owner == null || Time.timeScale <= 0) return;
        var effects = owner.GetComponent<XunjuuCombatImpactFeedback>();
        if (effects == null) effects = owner.gameObject.AddComponent<XunjuuCombatImpactFeedback>();
        effects.Burst(position, armed, contact);
    }

    private ParticleSystem Create(string label)
    {
        if (material == null) material = new Material(Shader.Find("Sprites/Default")) { name = "DYANATRO_Impactos" };
        var host = new GameObject(label);
        host.transform.SetParent(transform, false);
        var system = host.AddComponent<ParticleSystem>();
        system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = system.main;
        main.loop = false; main.playOnAwake = false; main.maxParticles = 128;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = .15f; main.startSpeed = 0;
        var emission = system.emission; emission.enabled = false;
        var shape = system.shape; shape.enabled = false;
        var size = system.sizeOverLifetime; size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 1, 1, 0));
        var color = system.colorOverLifetime; color.enabled = true;
        var fade = new Gradient();
        fade.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
            new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) });
        color.color = fade;
        var renderer = system.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return system;
    }

    private void Burst(Vector3 position, bool armed, bool contact)
    {
        if (armed && weapon == null) weapon = Create("Particulas_Macuahuitl");
        if (!armed && punch == null) punch = Create("Particulas_Puno");
        var system = armed ? weapon : punch;
        if (armed) WeaponBursts++; else PunchBursts++;
        var actor = GetComponent<SpriteRenderer>();
        var renderer = system.GetComponent<ParticleSystemRenderer>();
        if (actor != null) { renderer.sortingLayerID = actor.sortingLayerID; renderer.sortingOrder = actor.sortingOrder + 4; }
        Camera camera = Camera.main;
        Vector3 right = camera != null ? camera.transform.right : Vector3.right;
        Vector3 up = camera != null ? camera.transform.up : Vector3.up;
        int count = XunjuuPresentationPreferences.ReducedMotion ? 4 : contact ? (armed ? 20 : 12) : 5;
        for (int i = 0; i < count; i++)
        {
            float angle = (i / (float)count * Mathf.PI * 2) + Random.Range(-.13f, .13f);
            Vector3 direction = right * Mathf.Cos(angle) + up * Mathf.Sin(angle);
            var particle = new ParticleSystem.EmitParams
            {
                position = position,
                velocity = direction * Random.Range(contact ? .65f : .25f, armed ? 2.3f : 1.4f),
                startLifetime = contact ? Random.Range(.18f, .34f) : .16f,
                startSize = Random.Range(.035f, armed ? .085f : .11f),
                startColor = armed ? Color.Lerp(new Color(1, .65f, .16f), new Color(.68f, 1, .89f), i % 3 == 0 ? 1 : 0)
                    : Color.Lerp(new Color(.88f, .68f, .42f), new Color(1, .94f, .77f), i / (float)count),
                rotation = armed ? 45 : 0
            };
            system.Emit(particle, 1);
        }
        system.Play();
    }

    private void OnDisable()
    {
        if (punch != null) punch.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        if (weapon != null) weapon.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }
    private void OnDestroy() { if (material != null) Destroy(material); }
}
