using UnityEngine;
using UnityEngine.UI;

// Áreas explícitas: ninguna decoración se coloca detrás de la instrucción.
[DisallowMultipleComponent]
public sealed class XunjuuQuestCard : MonoBehaviour
{
    public Text Body {get;private set;}
    private Text heading,counter;
    private RectTransform progress;
    private GameObject progressTrack;
    private readonly GameObject[] dividers=new GameObject[9];
    private CanvasGroup group;
    private XunjuuPanelReveal reveal;
    private float target,shown;
    private bool visible;
    private int lastCount=-1,lastGoal=-1;
    public static XunjuuQuestCard Create(Transform parent,string name)
    {
        var root=XunjuuInterfaceTheme.Panel(parent,name,new Vector2(760,152),new Vector2(0,-110),new Color(.035f,.075f,.063f,.97f));
        root.GetComponent<XunjuuRoundedImage>().CornerRadius=20;
        var rt=root.GetComponent<RectTransform>();rt.anchorMin=rt.anchorMax=new Vector2(.5f,1);
        var outline=root.AddComponent<Outline>();outline.effectColor=new Color(.79f,.62f,.34f,.6f);outline.effectDistance=new Vector2(1,-1);
        var card=root.AddComponent<XunjuuQuestCard>();card.Build();return card;
    }
    private void Build()
    {
        group=gameObject.AddComponent<CanvasGroup>();group.blocksRaycasts=false;group.interactable=false;
        XunjuuWayfindingGraphic.Create(transform,"Sello_del_Recorrido",new Vector2(74,74),new Vector2(-327,8),XunjuuWayfindingGraphic.Symbol.Seal);
        heading=XunjuuInterfaceTheme.Label(transform,"Capitulo_Objetivo","",14,new Vector2(462,22),new Vector2(-3,47),XunjuuInterfaceTheme.Gold,TextAnchor.MiddleLeft);
        heading.fontStyle=FontStyle.Bold;
        XunjuuInterfaceTheme.Panel(transform,"Etiqueta_Contador",new Vector2(98,32),new Vector2(307,47),new Color(.16f,.24f,.18f));
        counter=XunjuuInterfaceTheme.Label(transform,"Contador_Objetivo","",20,new Vector2(88,28),new Vector2(307,47),XunjuuInterfaceTheme.Paper);
        Body=XunjuuInterfaceTheme.Label(transform,"Texto_Objetivo","",21,new Vector2(628,60),new Vector2(40,-3),XunjuuInterfaceTheme.Paper,TextAnchor.MiddleLeft);
        var track=XunjuuInterfaceTheme.Panel(transform,"Pista_Progreso",new Vector2(620,5),new Vector2(28,-55),new Color(.19f,.28f,.22f));progressTrack=track;
        var fill=XunjuuInterfaceTheme.Panel(track.transform,"Avance_Objetivo",new Vector2(620,5),new Vector2(-310,0),XunjuuInterfaceTheme.Gold);
        progress=fill.GetComponent<RectTransform>();progress.pivot=new Vector2(0,.5f);progress.localScale=new Vector3(0,1,1);
        for(int i=0;i<dividers.Length;i++)dividers[i]=XunjuuInterfaceTheme.Panel(track.transform,"Separador_"+i,new Vector2(3,9),Vector2.zero,new Color(.035f,.075f,.063f));
        reveal=gameObject.AddComponent<XunjuuPanelReveal>();
    }
    public void Set(string chapter,string instruction,int count,int goal)
    {
        bool changed=heading.text!=chapter;heading.text=chapter;Body.text=instruction;SetProgress(count,goal);
        if(changed)reveal.Replay();
    }
    public void SetProgress(int count,int goal)
    {
        if(count==lastCount&&goal==lastGoal)return;
        lastCount=count;lastGoal=goal;counter.text=goal>0?Mathf.Clamp(count,0,goal)+" / "+goal:"EN CURSO";
        counter.fontSize=goal>0?20:12;
        progressTrack.SetActive(goal>0);
        int segments=Mathf.Clamp(goal,1,10);
        for(int i=0;i<dividers.Length;i++)
        {
            dividers[i].SetActive(i<segments-1);
            dividers[i].GetComponent<RectTransform>().anchoredPosition=new Vector2(-310+620f*(i+1)/segments,0);
        }
        target=goal>0?Mathf.Clamp01(count/(float)goal):0;
    }
    private void LateUpdate()
    {
        if(Body==null)return;
        bool next=Body.gameObject.activeSelf;
        if(!next){group.alpha=0;visible=false;return;}
        if(!visible){visible=true;reveal.Replay();}
        shown=XunjuuPresentationPreferences.ReducedMotion?target:Mathf.Lerp(shown,target,1-Mathf.Exp(-Time.unscaledDeltaTime*12));
        if(Mathf.Abs(shown-target)<.001f)shown=target;
        progress.localScale=new Vector3(shown,1,1);
    }
}
