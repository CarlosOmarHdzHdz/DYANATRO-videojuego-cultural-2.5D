using UnityEngine;
using UnityEngine.UI;

// Additive onboarding/story layer. Existing mission components own all rewards,
// damage, counts and unlocks; this layer only observes actions and explains them.
public sealed class XunjuuOpeningJourney : MonoBehaviour
{
    private PlayerController player;
    private DyanatroGameDirector director;
    private XunjuuLevel2KillMission mission;
    private GameObject panel;
    private Text title,body,keyHint;
    private Button skip;
    private Vector3 previousPosition;
    private float distance,storyRemaining;
    private bool jumped;
    private int stage;
    private XunjuuLevel2KillMission.MissionPhase lastPhase;
    public bool TutorialActive {get;private set;}
    public int TutorialStage=>stage;
    public void Begin(PlayerController actor,Transform canvasRoot)
    {
        player=actor;director=GetComponent<DyanatroGameDirector>();mission=FindFirstObjectByType<XunjuuLevel2KillMission>();
        previousPosition=actor.transform.position;distance=0;stage=0;jumped=false;TutorialActive=true;
        lastPhase=XunjuuLevel2KillMission.MissionPhase.Locked;
        if(panel==null)
        {
            panel=new GameObject("Aprendizaje_y_Relato",typeof(RectTransform),typeof(Image));panel.transform.SetParent(canvasRoot,false);
            var rect=panel.GetComponent<RectTransform>();rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(0,0);
            rect.anchoredPosition=new Vector2(28,32);rect.sizeDelta=new Vector2(510,254);
            panel.GetComponent<Image>().color=new Color(.035f,.085f,.073f,.96f);panel.GetComponent<Image>().raycastTarget=false;
            var outline=panel.AddComponent<Outline>();outline.effectColor=new Color(.79f,.62f,.33f,.65f);outline.effectDistance=new Vector2(1,-1);
            title=Label(panel.transform,new Vector2(20,-16),new Vector2(310,35),20,new Color(1,.82f,.39f));
            title.resizeTextForBestFit=true;title.resizeTextMinSize=14;title.resizeTextMaxSize=20;
            var key=XunjuuInterfaceTheme.Panel(panel.transform,"Tecla_Actual",new Vector2(144,34),new Vector2(160,96),new Color(.20f,.29f,.23f));
            keyHint=XunjuuInterfaceTheme.Label(key.transform,"Tecla","",16,new Vector2(138,30),Vector2.zero,XunjuuInterfaceTheme.Paper);
            keyHint.fontStyle=FontStyle.Bold;
            body=Label(panel.transform,new Vector2(20,-60),new Vector2(470,142),21,Color.white);
            var button=new GameObject("Omitir_aprendizaje",typeof(RectTransform),typeof(Image),typeof(Button));button.transform.SetParent(panel.transform,false);
            var br=button.GetComponent<RectTransform>();br.anchorMin=br.anchorMax=br.pivot=new Vector2(0,0);br.anchoredPosition=new Vector2(20,12);br.sizeDelta=new Vector2(290,31);
            button.GetComponent<Image>().color=new Color(.22f,.18f,.12f,.95f);skip=button.GetComponent<Button>();skip.onClick.AddListener(FinishTutorial);
            Label(button.transform,Vector2.zero,br.sizeDelta,17,Color.white).text="Ya conozco los controles";
        }
        panel.SetActive(true);skip.gameObject.SetActive(true);ShowStep();
    }
    private static Text Label(Transform parent,Vector2 position,Vector2 size,int fontSize,Color color)
    {
        var go=new GameObject("Texto",typeof(RectTransform),typeof(Text));go.transform.SetParent(parent,false);
        var rt=go.GetComponent<RectTransform>();rt.anchorMin=rt.anchorMax=rt.pivot=new Vector2(0,1);rt.anchoredPosition=position;rt.sizeDelta=size;
        var text=go.GetComponent<Text>();text.font=XunjuuTypography.Regular;text.fontSize=fontSize;text.color=color;text.raycastTarget=false;text.alignment=TextAnchor.UpperLeft;
        return text;
    }
    private void Update()
    {
        if(player==null || panel==null)return;
        // Opening the morral pauses the world. Observe that action before the
        // time-scale guard, otherwise this tutorial step can never complete.
        var inventoryUi=player.GetComponent<XunjuuInventoryUI>();
        if(TutorialActive&&stage==3&&inventoryUi!=null&&inventoryUi.IsPanelOpen)FinishTutorial();
        if(!director.IsGameplayHudVisible||director.IsInventoryOpen||Time.timeScale<=0)
        {panel.SetActive(false);previousPosition=player.transform.position;return;}
        var notice=director.GetComponent<XunjuuMissionNotice>();
        if(!TutorialActive&&notice!=null&&notice.HasNotice){panel.SetActive(false);return;}
        if(TutorialActive)
        {
            panel.SetActive(true);
            Vector3 delta=player.transform.position-previousPosition;previousPosition=player.transform.position;delta.y=0;
            if(stage==0 && delta.magnitude<2)distance+=delta.magnitude;
            bool done=stage==0 && distance>=4;
            if(stage==1){jumped|=player.IsJumping();done=jumped && player.IsGrounded() && !player.IsJumping();}
            if(stage==2)done=player.IsAttacking() && !player.HasOrbitalWeapon();
            if(done){stage++;if(stage>=4)FinishTutorial();else ShowStep();}
            return;
        }
        if(mission!=null && mission.CurrentPhase!=lastPhase)
        {
            lastPhase=mission.CurrentPhase;
            // Los cambios de mision se muestran solo en el aviso bilingue central.
            panel.SetActive(false);storyRemaining=0;return;
        }
        storyRemaining=Mathf.Max(0,storyRemaining-Time.deltaTime);panel.SetActive(storyRemaining>0);
    }
    private void ShowStep()
    {
        body.fontSize=21;
        title.text="ANTES DEL CAMINO · "+(stage+1)+" / 4";
        keyHint.text=new[]{"W  A  S  D","ESPACIO","CLIC IZQ.","I"}[Mathf.Clamp(stage,0,3)];
        string[] text={
            "DYANATR’O sale al claro sin arma. Antes de buscar las flores, reconoce el terreno: camina cuatro metros con W, A, S y D.",
            "El sendero exige pasos seguros. Pulsa ESPACIO para saltar y espera a volver al suelo.",
            "Practica un golpe al aire con CLIC IZQUIERDO. Aún no tienes arma; primero aprenderás a moverte y a escuchar.",
            "Pulsa I para abrir tu morral. Aquí guardarás las palabras y recompensas del viaje. Pulsa I de nuevo para cerrarlo."};
        body.text=text[Mathf.Clamp(stage,0,3)];
    }
    public void FinishTutorial()
    {
        if(!TutorialActive)return;TutorialActive=false;stage=4;
        skip.gameObject.SetActive(false);
        director.OnOpeningTutorialCompleted();
        Story("I · LAS PALABRAS DEL CAMINO",XunjuuNarrative.TutorialAfter);
    }
    private void Story(string heading,string text)
    {title.text=heading;keyHint.text="RECORRIDO";body.text=text;body.fontSize=19;storyRemaining=14;panel.SetActive(true);}
    private void OnDestroy(){if(panel!=null)Destroy(panel);}
}
