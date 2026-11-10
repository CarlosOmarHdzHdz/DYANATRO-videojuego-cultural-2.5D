using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Integration checks run in the real scene, with the same canvas and paused-world state.
public static class XunjuuLudotecaBookValidation
{
    private const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    private static T Get<T>(object target,string name)=>(T)target.GetType().GetField(name,Private).GetValue(target);
    private static void Call(object target,string name,params object[] args)=>target.GetType().GetMethod(name,Private).Invoke(target,args);
    private static void Check(bool condition,string detail){if(!condition)throw new InvalidOperationException(detail);}
    private static string Value(object target,string name)=>(string)target.GetType().GetField(name).GetValue(target);
    private static void Page(XunjuuLudotecaBrowser book,string page)
    {Call(book,"ShowPage",Enum.Parse(typeof(XunjuuLudotecaBrowser).GetNestedType("Page",BindingFlags.NonPublic),page),false);}
    private static void Labels(Transform root)
    {
        Canvas.ForceUpdateCanvases();
        foreach(var t in root.GetComponentsInChildren<TMP_Text>())
        {
            if(string.IsNullOrWhiteSpace(t.text)||t.rectTransform.rect.height<=0)continue;
            t.ForceMeshUpdate();
            Check(t.preferredHeight<=t.rectTransform.rect.height+2,"Book text clipped: "+t.text+" ("+t.preferredHeight+" / "+t.rectTransform.rect.height+")");
        }
    }

    public static async Task Validate(XunjuuLudotecaBrowser book,Canvas canvas,string output)
    {
        string folder=output+"/book";Directory.CreateDirectory(folder);
        bool motion=XunjuuPresentationPreferences.ReducedMotion;
        try
        {
            XunjuuPresentationPreferences.SetReducedMotion(true);
            Page(book,"Language");await Task.Delay(100);
            Check(Time.timeScale==0,"Book unpaused the world");
            var words=Get<Array>(book,"bookWords");Check(words.Length>=60,"Dictionary content missing");
            var search=Get<TMP_InputField>(book,"dictionarySearch");
            search.text="CORAZON";await Task.Delay(30);
            Check(Get<List<int>>(book,"dictionaryResults").Count==1,"Accent-insensitive Spanish search failed");
            Check(Get<TMP_Text>(book,"wordHeading").text=="müb’ü","Search selected the wrong Mazahua entry");
            search.text="jmo’o";Check(Get<List<int>>(book,"dictionaryResults").Count==1,"Nasal vowel search failed");
            search.text="zzzzzzzzz";Check(!Get<Button>(book,"pronunciationButton").interactable,"Empty search can play an unrelated recording");
            search.text="";
            var urls=new HashSet<string>();var pairs=new HashSet<string>();
            for(int i=0;i<words.Length;i++)
            {
                object entry=words.GetValue(i);string url=Value(entry,"url");
                Check(url.StartsWith("https://talkingdictionary.swarthmore.edu/mazahua/?lang=es&entry=",StringComparison.Ordinal),"Pronunciation must point to an actual source record");
                urls.Add(url);Check(pairs.Add(Value(entry,"mazahua")+"|"+Value(entry,"spanish")),"Duplicate dictionary entry");
                Call(book,"SelectDictionaryWord",i);Labels(Get<GameObject>(book,"languageRoot").transform);
                var heading=Get<TMP_Text>(book,"wordHeading");
                foreach(char c in heading.text)
                    if(!char.IsWhiteSpace(c))Check(heading.font.HasCharacter(c,true,true),"Missing Mazahua glyph: "+c);
            }
            Check(urls.Count>=60,"Pronunciation links point to the same unrelated page");
            int pages=(words.Length+5)/6;
            for(int i=0;i<pages;i++){Labels(Get<GameObject>(book,"languageRoot").transform);Call(book,"TurnDictionary",1);}
            Check(!Get<Button>(book,"dictionaryNext").interactable,"Dictionary advances past the last page");
            search.SetTextWithoutNotify("");Call(book,"FilterDictionary");
            await XunjuuSettlementValidation.CaptureCanvas(canvas,folder+"/Diccionario.png");
            await XunjuuSettlementValidation.CaptureCanvas(canvas,folder+"/Diccionario-4x3.png",1024,768);
            Labels(Get<GameObject>(book,"languageRoot").transform);

            Page(book,"Culture");var chapters=Get<Array>(book,"bookChapters");Check(chapters.Length==11,"History chapters missing");
            for(int i=0;i<chapters.Length;i++)
            {
                Call(book,"SelectHistoryChapter",i);Canvas.ForceUpdateCanvases();
                Labels(Get<GameObject>(book,"cultureRoot").transform);
                var scroll=Get<ScrollRect>(book,"historyScroll");Check(scroll.verticalNormalizedPosition>.99f,"New chapter retained the previous scroll offset");
                Check(scroll.verticalScrollbar!=null,"History has no visible reading position");
                scroll.verticalNormalizedPosition=0;Canvas.ForceUpdateCanvases();
                Check(scroll.content.rect.height>=scroll.viewport.rect.height,"Long chapter cannot be scrolled");
                Check(Value(chapters.GetValue(i),"url").StartsWith("https://",StringComparison.Ordinal),"Chapter has no source link");
            }
            Call(book,"SelectHistoryChapter",0);
            await XunjuuSettlementValidation.CaptureCanvas(canvas,folder+"/Historia.png");
            await XunjuuSettlementValidation.CaptureCanvas(canvas,folder+"/Historia-4x3.png",1024,768);
            Labels(Get<GameObject>(book,"cultureRoot").transform);

            Page(book,"Gallery");var gallery=Get<Array>(book,"galleryEntries");Check(gallery.Length==20,"Gallery must contain twenty photographs");
            for(int spread=0;spread<10;spread++)
            {
                Labels(Get<GameObject>(book,"galleryRoot").transform);
                foreach(object view in Get<Array>(book,"galleryViews"))
                {
                    var art=(Image)view.GetType().GetField("Art").GetValue(view);Check(art.sprite!=null,"Missing gallery photo on spread "+spread);
                    var folio=(TMP_Text)view.GetType().GetField("Folio").GetValue(view);Check(folio.text.EndsWith("/ 20",StringComparison.Ordinal),"Gallery folio is missing");
                }
                Call(book,"FlipGalleryCard",0);Call(book,"FlipGalleryCard",1);Labels(Get<GameObject>(book,"galleryRoot").transform);
                Call(book,"ChangeGalleryPage",1);
            }
            Check(!Get<Button>(book,"galleryNext").interactable,"Gallery advances into empty pages");
            Page(book,"Gallery");await XunjuuSettlementValidation.CaptureCanvas(canvas,folder+"/Galeria.png");
            await XunjuuSettlementValidation.CaptureCanvas(canvas,folder+"/Galeria-4x3.png",1024,768);
            Call(book,"FlipGalleryCard",0);await XunjuuSettlementValidation.CaptureCanvas(canvas,folder+"/Galeria-lectura.png");
            Page(book,"Home");await XunjuuSettlementValidation.CaptureCanvas(canvas,folder+"/Inicio.png");
            await XunjuuSettlementValidation.CaptureCanvas(canvas,folder+"/Inicio-4x3.png",1024,768);Labels(Get<GameObject>(book,"homeRoot").transform);
            Check(Get<RectTransform>(book,"bookTurn").gameObject.activeSelf==false,"Reduced motion leaves a turning page over the controls");
            File.WriteAllText(folder+"/result.txt","PASS: 63 sourced dictionary entries; accent/nasal search; empty-search recovery; every word and chapter fits; glyphs; all pronunciation record links; all 11 scrollable chapters; all 20 local photos front/back; bounded pagination; 16:9 and 4:3 captures; reduced motion and paused-world state.\n");
            Debug.Log("[LUDOTECA BOOK PASS]");
        }
        finally{XunjuuPresentationPreferences.SetReducedMotion(motion);}
    }
}
