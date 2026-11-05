using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// The story is authored here and rendered entirely with resources already in Unity.
public sealed class XunjuuIllustratedPrologue : MonoBehaviour
{
    private sealed class Page
    {
        public GameObject root;
        public CanvasGroup group;
        public Text chapter,title,body;
        public Image main,second,third;
    }
    private IReadOnlyList<XunjuuNarrative.Beat> beats=XunjuuNarrative.Prologue;
    private bool closing;
    private Text storyKind,help;
    private readonly Page[] pages=new Page[2];
    private readonly Image[] markers=new Image[5];
    private Button next,previous,automatic;
    private Text nextLabel,autoLabel;
    private UnityAction skip;
    private int request;
    private bool autoAdvance=true;
    private Sprite landscape,flower,plant,mint,deer,logo;
    public Button SkipButton {get;private set;}
    public int CurrentPage {get;private set;}
    public bool IsPlaying {get;private set;}
    public bool CanAdvance=>IsPlaying&&next!=null&&next.interactable;
    public int PageCount=>beats.Count;
    public bool IsEpilogue=>closing;

    public void Initialize(UnityAction skipAction)
    {
        skip=skipAction;
        landscape=WholeTexture("Sprites/UI/MenuHighlands_20261019");
        flower=XunjuuPresentationSprites.Load("Sprites/Collectibles/FlorMemoria_v2",1,Vector2.one*.5f);
        plant=XunjuuMedicinalPlantCatalog.GetSprite(XunjuuMedicinalPlantCatalog.Find("manzanilla"));
        mint=XunjuuMedicinalPlantCatalog.GetSprite(XunjuuMedicinalPlantCatalog.Find("hierbabuena"));
        deer=XunjuuFaunaCatalog.GetSprite(XunjuuFaunaCatalog.Find("venado_cola_blanca"));
        logo=WholeTexture("Sprites/UI/DYANATRO_Logo_Tejido_20261027");
        for(int i=0;i<pages.Length;i++)pages[i]=BuildPage(i);
        storyKind=XunjuuInterfaceTheme.Label(transform,"Tipo_de_relato","DYANATR’O  /  UN RELATO DE FICCIÓN",15,new Vector2(950,30),new Vector2(-400,465),XunjuuInterfaceTheme.Gold,TextAnchor.MiddleLeft);
        SkipButton=XunjuuModalStyle.Action(transform,"Saltar_Relato","Saltar relato",new Vector2(216,52),new Vector2(750,465),()=>skip?.Invoke(),XunjuuModalStyle.Quiet);
        previous=XunjuuModalStyle.Action(transform,"Anterior_Relato","Anterior",new Vector2(176,54),new Vector2(260,-402),Previous,XunjuuModalStyle.Quiet);
        next=XunjuuModalStyle.Action(transform,"Continuar_Relato","Continuar",new Vector2(280,54),new Vector2(506,-402),Next,XunjuuInterfaceTheme.Gold);
        nextLabel=next.GetComponentInChildren<Text>();
        automatic=XunjuuModalStyle.Action(transform,"Lectura_Automatica","",new Vector2(278,44),new Vector2(-580,-402),()=>SetAutoAdvance(!autoAdvance),XunjuuModalStyle.Accent);
        autoLabel=automatic.GetComponentInChildren<Text>();autoLabel.fontSize=16;SetAutoAdvance(true);
        help=XunjuuInterfaceTheme.Label(transform,"Ayuda_Relato","ESPACIO / → continuar   ·   ← volver   ·   A lectura automática   ·   ESC saltar",14,new Vector2(1100,28),new Vector2(0,-474),XunjuuInterfaceTheme.Muted);
        for(int i=0;i<markers.Length;i++)markers[i]=XunjuuInterfaceTheme.Panel(transform,"Pagina_"+(i+1),new Vector2(43,4),new Vector2((i-2)*55,-441),XunjuuInterfaceTheme.Gold).GetComponent<Image>();
    }
    private static Sprite WholeTexture(string resource)
    {
        var texture=Resources.Load<Texture2D>(resource);
        // UI backgrounds are GPU-only textures. FullRect needs no CPU pixel copy.
        return texture!=null?Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),Vector2.one*.5f,100,0,SpriteMeshType.FullRect):null;
    }
    private Page BuildPage(int index)
    {
        var page=new Page();page.root=new GameObject("Pagina_Relato_"+index,typeof(RectTransform),typeof(CanvasGroup));page.root.transform.SetParent(transform,false);
        var rect=page.root.GetComponent<RectTransform>();rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
        page.group=page.root.GetComponent<CanvasGroup>();page.group.blocksRaycasts=false;page.group.interactable=false;page.group.alpha=0;
        var background=ImageAt(page.root.transform,"Paisaje",landscape,new Vector2(1980,1130),Vector2.zero);
        background.color=new Color(.48f,.59f,.51f,.40f);background.preserveAspect=false;
        XunjuuInterfaceTheme.Panel(page.root.transform,"Velo",new Vector2(2400,1500),Vector2.zero,new Color(.015f,.04f,.032f,.68f));
        var picture=XunjuuInterfaceTheme.Panel(page.root.transform,"Lamina_Ilustrada",new Vector2(750,648),new Vector2(-475,22),new Color(.025f,.07f,.055f,.96f));
        var border=new GameObject("Borde_Lamina",typeof(RectTransform),typeof(XunjuuModalOutline));border.transform.SetParent(picture.transform,false);
        XunjuuInterfaceTheme.Rect(border,new Vector2(750,648),Vector2.zero);border.GetComponent<XunjuuModalOutline>().color=new Color(.83f,.65f,.33f,.6f);border.GetComponent<XunjuuModalOutline>().raycastTarget=false;
        var viewport=new GameObject("Marco_Imagen",typeof(RectTransform),typeof(RectMask2D));viewport.transform.SetParent(picture.transform,false);
        XunjuuInterfaceTheme.Rect(viewport,new Vector2(682,568),new Vector2(0,15));
        page.main=ImageAt(viewport.transform,"Imagen_Principal",null,new Vector2(682,568),Vector2.zero);
        page.main.gameObject.AddComponent<AspectRatioFitter>().enabled=false;
        page.second=ImageAt(viewport.transform,"Imagen_Secundaria",null,new Vector2(274,280),new Vector2(-155,-102));
        page.third=ImageAt(viewport.transform,"Imagen_Tercera",null,new Vector2(274,280),new Vector2(155,-102));
        XunjuuInterfaceTheme.Panel(picture.transform,"Costura_Lamina",new Vector2(682,1),new Vector2(0,-298),new Color(.83f,.65f,.33f,.35f));
        var textCard=XunjuuInterfaceTheme.Panel(page.root.transform,"Relato",new Vector2(824,648),new Vector2(402,22),new Color(.025f,.07f,.055f,.93f));
        textCard.GetComponent<XunjuuRoundedImage>().CornerRadius=22;
        page.chapter=XunjuuInterfaceTheme.Label(textCard.transform,"Capitulo","",14,new Vector2(724,26),new Vector2(0,260),XunjuuInterfaceTheme.Gold,TextAnchor.MiddleLeft);
        page.title=XunjuuInterfaceTheme.Label(textCard.transform,"Titulo","",43,new Vector2(724,142),new Vector2(0,163),XunjuuInterfaceTheme.Paper,TextAnchor.MiddleLeft);page.title.fontStyle=FontStyle.Bold;
        page.body=XunjuuInterfaceTheme.Label(textCard.transform,"Narracion","",27,new Vector2(724,254),new Vector2(0,-64),XunjuuInterfaceTheme.Paper,TextAnchor.UpperLeft);
        XunjuuModalStyle.Rule(textCard.transform,-239,724);
        XunjuuInterfaceTheme.Label(textCard.transform,"Motivo","MEMORIA  /  PALABRAS  /  TERRITORIO",12,new Vector2(724,24),new Vector2(0,-274),XunjuuInterfaceTheme.Muted,TextAnchor.MiddleLeft);
        return page;
    }
    private static Image ImageAt(Transform parent,string name,Sprite sprite,Vector2 size,Vector2 at)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(Image));go.transform.SetParent(parent,false);XunjuuInterfaceTheme.Rect(go,size,at);
        var image=go.GetComponent<Image>();image.sprite=sprite;image.preserveAspect=true;image.raycastTarget=false;return image;
    }
    private void Paint(Page page,int index)
    {
        var beat=beats[index];var kind=beat.Picture;
        bool village=kind==XunjuuNarrative.Illustration.Village||kind==XunjuuNarrative.Illustration.ShadowVillage;
        bool knowledge=kind==XunjuuNarrative.Illustration.Knowledge;
        page.chapter.text=(closing?"EPÍLOGO":"PRÓLOGO")+"  /  "+(index+1).ToString("00")+" DE "+PageCount.ToString("00");
        page.title.text=beat.Title;page.body.text=beat.Body;
        page.main.sprite=village?landscape:kind==XunjuuNarrative.Illustration.Flower?flower:knowledge?deer:logo;
        page.main.color=kind==XunjuuNarrative.Illustration.ShadowVillage?new Color(.52f,.61f,.57f,1):Color.white;
        var fitter=page.main.GetComponent<AspectRatioFitter>();fitter.enabled=false;
        XunjuuInterfaceTheme.Rect(page.main.gameObject,knowledge?new Vector2(500,252):kind==XunjuuNarrative.Illustration.Logo?new Vector2(682,280):new Vector2(682,568),knowledge?new Vector2(0,150):Vector2.zero);
        if(village){fitter.aspectRatio=landscape.rect.width/landscape.rect.height;fitter.aspectMode=AspectRatioFitter.AspectMode.EnvelopeParent;fitter.enabled=true;}
        page.second.sprite=plant;page.third.sprite=mint;page.second.gameObject.SetActive(knowledge);page.third.gameObject.SetActive(knowledge);
    }

    public void Next(){if(CanAdvance)request=1;}
    public void Previous(){if(CanAdvance&&CurrentPage>0)request=-1;}
    public void SetAutoAdvance(bool value){autoAdvance=value;if(autoLabel!=null)autoLabel.text=value?"LECTURA AUTOMÁTICA: SÍ":"LECTURA AUTOMÁTICA: NO";}
    private void Controls(bool enabled)
    {
        next.interactable=automatic.interactable=enabled;previous.interactable=enabled&&CurrentPage>0;
        nextLabel.text=CurrentPage==PageCount-1?(closing?"Cerrar relato":"Comenzar recorrido"):"Continuar";
        for(int i=0;i<markers.Length;i++)
        {
            markers[i].gameObject.SetActive(i<PageCount);markers[i].rectTransform.anchoredPosition=new Vector2((i-(PageCount-1)*.5f)*55,-441);
            markers[i].color=i<=CurrentPage?XunjuuInterfaceTheme.Gold:new Color(.25f,.32f,.27f);
        }
    }
    public IEnumerator Play(Func<bool> shouldSkip,float minimumSeconds,bool epilogue=false)
    {
        closing=epilogue;beats=closing?XunjuuNarrative.Epilogue:XunjuuNarrative.Prologue;
        storyKind.text=closing?"DYANATR’O  /  LA PROMESA DEL REGRESO":"DYANATR’O  /  LAS SOMBRAS DEL OLVIDO · FICCIÓN";
        SkipButton.GetComponentInChildren<Text>().text=closing?"Omitir cierre":"Saltar relato";
        if(EventSystem.current!=null)EventSystem.current.SetSelectedGameObject(null);
        IsPlaying=true;CurrentPage=0;request=0;int active=0;
        pages[0].group.alpha=pages[1].group.alpha=0;Paint(pages[active],0);Controls(false);
        yield return Fade(null,pages[active],shouldSkip);Controls(true);
        while(!shouldSkip())
        {
            float elapsed=0;request=0;
            // Allow enough time to read. Automatic mode can be disabled without leaving the story.
            float duration=Mathf.Max(minimumSeconds,beats[CurrentPage].Body.Length/24f+2);
            while(!shouldSkip()&&request==0)
            {
                if(Input.GetKeyDown(KeyCode.Escape)){skip?.Invoke();break;}
                bool ownsSubmit=EventSystem.current==null||EventSystem.current.currentSelectedGameObject==null;
                if(Input.GetKeyDown(KeyCode.Space)||Input.GetKeyDown(KeyCode.RightArrow)||(ownsSubmit&&Input.GetKeyDown(KeyCode.Return)))Next();
                if(Input.GetKeyDown(KeyCode.A))SetAutoAdvance(!autoAdvance);
                if(Input.GetKeyDown(KeyCode.LeftArrow))Previous();
                if(autoAdvance){elapsed+=Time.unscaledDeltaTime;if(elapsed>=duration)request=1;}
                yield return null;
            }
            if(shouldSkip())break;
            int target=CurrentPage+request;if(target>=PageCount)break;if(target<0)continue;
            int incoming=1-active;CurrentPage=target;Paint(pages[incoming],CurrentPage);Controls(false);
            yield return Fade(pages[active],pages[incoming],shouldSkip);active=incoming;Controls(true);
        }
        Controls(false);IsPlaying=false;
    }
    private IEnumerator Fade(Page outgoing,Page incoming,Func<bool> shouldSkip)
    {
        float duration=XunjuuPresentationPreferences.ReducedMotion?0:.48f,elapsed=0;
        while(elapsed<duration&&!shouldSkip())
        {
            elapsed+=Time.unscaledDeltaTime;float t=Mathf.SmoothStep(0,1,Mathf.Clamp01(elapsed/duration));
            incoming.group.alpha=t;if(outgoing!=null)outgoing.group.alpha=1-t;yield return null;
        }
        incoming.group.alpha=1;if(outgoing!=null)outgoing.group.alpha=0;
    }
    private void OnDisable(){IsPlaying=false;}
    private void OnDestroy(){if(landscape!=null)Destroy(landscape);if(logo!=null)Destroy(logo);}
}
