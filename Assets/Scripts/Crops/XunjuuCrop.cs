using System.Collections;
using UnityEngine;

// ============================================================================
// Xunjuú v0.1 - Cultivo interactivo
// Acción: cultivar, podar con golpes, cosechar y guardar productos.
// ============================================================================
[DisallowMultipleComponent]
public sealed class XunjuuCrop : XunjuuHitInteractable
{
    public enum CropState
    {
        Empty,
        Growing,
        Ready
    }

    [Header("Xunjuú v0.1 - Identidad")]
    [SerializeField] private string cropId = "maiz";
    [SerializeField] private string cropDisplayName = "Maíz";
    [SerializeField] private bool showIndividualName;

    [Header("Xunjuú v0.1 - Crecimiento")]
    [SerializeField] private CropState state = CropState.Ready;
    [SerializeField] private Sprite[] growthSprites;
    [SerializeField, Min(1f)] private float growthSeconds = 22f;
    [SerializeField, Min(1)] private int pruningHitsToHarvest = 2;
    [SerializeField] private bool regrowsAutomatically = true;
    [SerializeField, Min(0f)] private float regrowDelay = 12f;

    [Header("Xunjuú v0.1 - Cosecha")]
    [SerializeField] private string harvestItemId = "mazorca";
    [SerializeField] private string harvestDisplayName = "Mazorca";
    [SerializeField, Min(1)] private int harvestAmount = 2;
    [SerializeField] private Sprite inventoryIcon;
    [SerializeField] private GameObject harvestDropPrefab;

    private SpriteRenderer cropRenderer;
    private Collider cropCollider;
    private int remainingPruningHits;
    private float growthStartedAt;
    private Vector3 stableScale;
    private float collisionHeight, collisionRadius, collisionBase;
    private float hitFlashUntil;
    private Color growthColor = Color.white;

    public CropState State => state;
    public string CropId => cropId;
    public override bool IsVisuallyAvailable => state != CropState.Empty;
    public override bool IsInteractionAvailable => true;

    private void Awake()
    {
        cropRenderer = GetComponentInChildren<SpriteRenderer>();
        if (inventoryIcon == null)
            inventoryIcon = Resources.Load<Sprite>("Sprites/Items/maiz");
        stableScale = transform.localScale;
        remainingPruningHits = pruningHitsToHarvest;
        EnsureCollider();
        EnsureEditableName();
        ApplyVisualState();
    }

    private void Update()
    {
        if (state != CropState.Growing)
            return;

        float progress = Mathf.Clamp01((Time.time - growthStartedAt) / growthSeconds);
        ApplyGrowthVisual(progress);
        if (progress >= 1f)
            SetReady();
    }

    private void LateUpdate()
    {
        if(cropRenderer==null||state==CropState.Empty)return;
        float pulse=Mathf.Clamp01((hitFlashUntil-Time.time)/.14f);
        cropRenderer.color=Color.Lerp(growthColor,new Color(1f,.84f,.40f),pulse*.65f);
    }

    private void OnValidate()
    {
        growthSeconds = Mathf.Max(1f, growthSeconds);
        pruningHitsToHarvest = Mathf.Max(1, pruningHitsToHarvest);
        harvestAmount = Mathf.Max(1, harvestAmount);
    }

    // ACCIÓN: plantar en suelo vacío o podar y cosechar una planta existente.
    public override bool ReceiveHit(int damage, GameObject source)
    {
        if (state == CropState.Empty)
        {
            Plant();
            return state != CropState.Empty;
        }

        remainingPruningHits--;
        PlayHitAnimation();
        if (remainingPruningHits <= 0)
            Harvest(source);
        return true;
    }

    // ACCIÓN: iniciar manualmente el ciclo de cultivo desde el Inspector.
    [ContextMenu("Xunjuú v0.1/Cultivar")]
    public void Plant()
    {
        if(state==CropState.Empty&&IsPassageOccupied())return;
        StopAllCoroutines();
        state = CropState.Growing;
        growthStartedAt = Time.time;
        remainingPruningHits = pruningHitsToHarvest;
        SetRendererVisible(true);
        ApplyGrowthVisual(0f);
    }

    // ACCIÓN: dejar la planta lista para probar la cosecha.
    [ContextMenu("Xunjuú v0.1/Marcar como lista")]
    public void SetReady()
    {
        state = CropState.Ready;
        remainingPruningHits = pruningHitsToHarvest;
        SetRendererVisible(true);
        ApplyGrowthVisual(1f);
    }

    // ACCIÓN: soltar la mazorca en el mundo y dejar preparado el siguiente ciclo.
    private void Harvest(GameObject source)
    {
        Vector3 dropPosition = transform.position + Vector3.up * 0.32f;
        // Young stalks can also be cleared, but only mature maize yields cobs.
        bool mature=state==CropState.Ready;
        if (mature && harvestDropPrefab != null)
        {
            GameObject drop = Instantiate(harvestDropPrefab, dropPosition, Quaternion.identity);
            drop.name = "Cosecha_" + harvestDisplayName;
            XunjuuWorldItemPickup pickup = drop.GetComponent<XunjuuWorldItemPickup>();
            if (pickup == null)
                pickup = drop.AddComponent<XunjuuWorldItemPickup>();
            pickup.Configure(harvestItemId, harvestDisplayName, harvestAmount, inventoryIcon);
            pickup.Launch(dropPosition);
        }
        else if(mature)
        {
            XunjuuWorldItemPickup.Spawn(dropPosition, harvestItemId, harvestDisplayName, harvestAmount, inventoryIcon);
        }

        state = CropState.Empty;
        SetRendererVisible(false);
        if (regrowsAutomatically)
            StartCoroutine(Regrow());
    }

    private IEnumerator Regrow()
    {
        yield return new WaitForSeconds(regrowDelay);
        // Do not regrow a solid stalk around a player using the cleared passage.
        while (true)
        {
            if (!IsPassageOccupied()) break;
            yield return new WaitForSeconds(.5f);
        }
        Plant();
    }

    private bool IsPassageOccupied()
    {
        var player=FindFirstObjectByType<PlayerController>();
        if(player==null||cropCollider==null)return false;
        Bounds passage=cropCollider.bounds;passage.Expand(.15f);
        foreach(var shape in player.GetComponentsInChildren<Collider>())
            if(shape.enabled&&!shape.isTrigger&&passage.Intersects(shape.bounds))return true;
        return false;
    }

    private void ApplyVisualState()
    {
        if (state == CropState.Empty)
            SetRendererVisible(false);
        else if (state == CropState.Ready)
            SetReady();
        else
        {
            growthStartedAt = Time.time;
            SetRendererVisible(true);
            ApplyGrowthVisual(0f);
        }
    }

    private void ApplyGrowthVisual(float progress)
    {
        if (cropRenderer == null)
            return;

        if (growthSprites != null && growthSprites.Length > 0)
        {
            int index = Mathf.Clamp(Mathf.FloorToInt(progress * growthSprites.Length), 0, growthSprites.Length - 1);
            if (growthSprites[index] != null)
                cropRenderer.sprite = growthSprites[index];
        }

        float scale = Mathf.Lerp(0.38f, 1f, Mathf.SmoothStep(0f, 1f, progress));
        transform.localScale = new Vector3(stableScale.x * scale, stableScale.y * scale, stableScale.z);
        UpdateColliderShape();
        growthColor = Color.Lerp(new Color(0.48f, 0.8f, 0.24f, 1f), Color.white, progress);
    }

    private void PlayHitAnimation()
    {
        // A brief colour pulse gives feedback without shifting the stalk or its collider.
        hitFlashUntil=Time.time+.14f;
    }

    private void EnsureCollider()
    {
        cropCollider = GetComponent<Collider>();
        if (cropCollider == null)
        {
            CapsuleCollider capsule = gameObject.AddComponent<CapsuleCollider>();
            capsule.isTrigger = false;
            cropCollider = capsule;
        }
        float visualHeight=cropRenderer!=null&&cropRenderer.sprite!=null?cropRenderer.bounds.size.y:1.6f;
        collisionHeight=Mathf.Clamp(visualHeight*.85f,1.3f,2.1f);
        collisionRadius=.34f;
        collisionBase=cropRenderer!=null&&cropRenderer.sprite!=null?cropRenderer.bounds.min.y-transform.position.y:0f;
        UpdateColliderShape();
    }

    private void UpdateColliderShape()
    {
        if(!(cropCollider is CapsuleCollider capsule))return;
        // Root scale belongs to the artwork. The physical stalk keeps world dimensions
        // during growth, so a short plant is still reachable by the player's hit volume.
        Vector3 scale=transform.lossyScale;
        float horizontal=Mathf.Max(.001f,Mathf.Max(Mathf.Abs(scale.x),Mathf.Abs(scale.z)));
        float vertical=Mathf.Max(.001f,Mathf.Abs(scale.y));
        capsule.direction=1;capsule.radius=collisionRadius/horizontal;
        capsule.height=Mathf.Max(capsule.radius*2,collisionHeight/vertical);
        capsule.center=new Vector3(0,(collisionBase+collisionHeight*.5f)/vertical,0);
    }

    private void EnsureEditableName()
    {
        string editableName = string.IsNullOrWhiteSpace(cropDisplayName) ? cropId : cropDisplayName;
        XunjuuWorldLabel label = GetComponent<XunjuuWorldLabel>();
        if (label != null)
            label.Configure(editableName, showIndividualName, new Vector3(0f, 1.65f, 0f));
    }

    private void SetRendererVisible(bool visible)
    {
        if (cropRenderer != null)
            cropRenderer.enabled = visible;
        if (cropCollider != null)
        {
            // Empty soil is still hittable for planting but no longer blocks movement.
            cropCollider.isTrigger = state == CropState.Empty;
        }
    }
}
