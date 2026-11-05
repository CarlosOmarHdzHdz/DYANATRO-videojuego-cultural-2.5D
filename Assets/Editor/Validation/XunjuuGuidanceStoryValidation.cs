using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class XunjuuGuidanceStoryValidation
{
    const string Key="Xunjuu.GuidanceStoryValidation",Output="output/guidance-story-20261101";
    const BindingFlags Private=BindingFlags.NonPublic|BindingFlags.Instance;
    [InitializeOnLoadMethod]static void Subscribe(){EditorApplication.playModeStateChanged+=Changed;}
    public static void Run(){Directory.CreateDirectory(Output);EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();}
    static void Changed(PlayModeStateChange state)
    {
        if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false))Test();
        if(state==PlayModeStateChange.EnteredEditMode&&SessionState.GetBool(Key+".done",false))
        {SessionState.SetBool(Key+".done",false);if(Application.isBatchMode)EditorApplication.Exit(SessionState.GetInt(Key+".code",1));}
    }
    static async void Test()
    {
        int result=1;
        try
        {
            var director=UnityEngine.Object.FindFirstObjectByType<DyanatroGameDirector>();
            float end=Time.realtimeSinceStartup+60;
            while(Time.realtimeSinceStartup<end&&XunjuuSettlementPlan.Fields.Count==0)await Task.Delay(100);
            director.BeginGameForValidation();
            var story=UnityEngine.Object.FindFirstObjectByType<XunjuuIllustratedPrologue>(FindObjectsInactive.Include);
            for(int i=0;i<150&&(!director.IsWorldReady||story==null||!story.IsPlaying||!director.IsTimelinePrologueVisible);i++)
            {await Task.Delay(100);if(story==null)story=UnityEngine.Object.FindFirstObjectByType<XunjuuIllustratedPrologue>(FindObjectsInactive.Include);}
            Check(director.IsTimelinePrologueVisible&&!director.IsIntroVideoVisible,"Native illustrated story did not open directly");
            Check(story!=null&&story.IsPlaying&&story.PageCount==5,"Five-page native story missing");
            story.SetAutoAdvance(false);await Ready(story,0);
            var player=UnityEngine.Object.FindFirstObjectByType<PlayerController>();
            var canvas=story.GetComponentInParent<Canvas>();
            Check(!player.enabled&&!director.IsGameplayHudVisible,"Gameplay leaked into the story");
            await CapturePage(story,canvas,0);
            story.Next();await Ready(story,1);
            story.Previous();await Ready(story,0);
            for(int page=1;page<story.PageCount;page++)
            {story.Next();await Ready(story,page);await CapturePage(story,canvas,page);}
            await XunjuuSettlementValidation.CaptureCanvas(canvas,Output+"/prologo-4x3.png",1024,768);
            await XunjuuSettlementValidation.CaptureCanvas(canvas,Output+"/prologo-ultrawide.png",2560,1080);
            story.Next();await Task.Delay(300);Check(!story.IsPlaying&&!director.IsInPrologue&&player.enabled,"Final page did not restore control");
            // Re-enter the same native story and exercise its skip path.
            director.StartCoroutine((IEnumerator)typeof(DyanatroGameDirector).GetMethod("PrologueTimeline",Private).Invoke(director,null));
            await Task.Delay(600);director.SkipTimelineForValidation();await Task.Delay(200);
            Check(!director.IsInPrologue&&!story.IsPlaying&&player.enabled,"Skip did not restore control");
            director.GetComponent<XunjuuOpeningJourney>()?.FinishTutorial();

            var host=new GameObject("QA_Guia",typeof(Canvas),typeof(CanvasScaler));
            var guideCanvas=host.GetComponent<Canvas>();guideCanvas.renderMode=RenderMode.ScreenSpaceOverlay;
            var guide=XunjuuObjectiveGuide.Create(host.transform);guide.Present("Huerto de plantas",54,Vector2.right);
            var needle=guide.transform.Find("Direccion_Objetivo").GetComponent<RectTransform>();
            Check(Vector3.Dot(needle.localRotation*Vector3.up,Vector3.right)>.999f,"First direction points away from target");
            Check(!guide.GetComponentsInChildren<Graphic>().Any(g=>g.raycastTarget),"Guide intercepts gameplay clicks");
            await XunjuuSettlementValidation.CaptureCanvas(guideCanvas,Output+"/guia.png");
            guide.gameObject.SetActive(false);guide.gameObject.SetActive(true);guide.Present("Flor de memoria",.4f,Vector2.up);
            Check(guide.GetComponentsInChildren<Text>().Any(t=>t.text=="AQUÍ"),"Near-target label missing");
            Check(Vector3.Dot(needle.localRotation*Vector3.up,Vector3.up)>.999f,"Reopened guide retains old direction");
            await XunjuuSettlementValidation.CaptureCanvas(guideCanvas,Output+"/guia-cerca.png");
            UnityEngine.Object.Destroy(host);
            File.WriteAllText(Output+"/result.txt","PASS: five illustrated pages with existing local resources; next/previous; end and skip restore input; story text fits and images exist; 4:3 and ultrawide renders; guide starts in the correct direction, near-target label, no input interception.\n");
            Debug.Log("[GUIDANCE STORY PASS]");result=0;
        }
        catch(Exception e){Debug.LogException(e);}
        finally{Time.timeScale=1;SessionState.SetBool(Key,false);SessionState.SetInt(Key+".code",result);SessionState.SetBool(Key+".done",true);EditorApplication.ExitPlaymode();}
    }
    static async Task Ready(XunjuuIllustratedPrologue story,int page)
    {
        float end=Time.realtimeSinceStartup+15;
        while(Time.realtimeSinceStartup<end&&(story.CurrentPage!=page||!story.CanAdvance))await Task.Delay(100);
        Check(story.CurrentPage==page&&story.CanAdvance,"Story not ready for page "+page+"; actual="+story.CurrentPage+" playing="+story.IsPlaying);
    }
    static async Task CapturePage(XunjuuIllustratedPrologue story,Canvas canvas,int index)
    {
        Canvas.ForceUpdateCanvases();
        var visible=story.GetComponentsInChildren<CanvasGroup>().Where(g=>g.name.StartsWith("Pagina_Relato_")&&g.alpha>.99f).ToArray();
        Check(visible.Length==1,"A single story page must be visible");
        foreach(var group in visible)
        {
            foreach(var text in group.GetComponentsInChildren<Text>())Check(text.preferredHeight<=text.rectTransform.rect.height+1,"Clipped story text: "+text.name);
            Check(group.GetComponentsInChildren<Image>().First(i=>i.name=="Imagen_Principal").sprite!=null,"Missing story illustration");
        }
        await XunjuuSettlementValidation.CaptureCanvas(canvas,Output+"/prologo-"+(index+1)+".png");
    }
    static void Check(bool value,string message){if(!value)throw new Exception(message);}
}
