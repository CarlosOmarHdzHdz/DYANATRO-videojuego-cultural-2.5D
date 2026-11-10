using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// El libro usa recursos locales. Solo los enlaces de fuentes abren una página externa.
public sealed partial class XunjuuLudotecaBrowser
{
    [Serializable] private sealed class BookWord
    {
        public string mazahua, spanish, source, speaker, url, note, pronunciation;
    }
    [Serializable] private sealed class WordCollection { public BookWord[] entries; }
    [Serializable] private sealed class BookChapter
    {
        public string period, title, body, source, url, question, image;
    }
    [Serializable] private sealed class HistoryCollection { public BookChapter[] chapters; }
    [Serializable] private sealed class BookPhoto
    {
        public string title, description, credit, sourceUrl, resource;
    }
    [Serializable] private sealed class PhotoCollection { public BookPhoto[] entries; }

    private static readonly Color BookInk = new Color(.25f,.18f,.12f);
    private static readonly Color BookPaper = new Color(.963f,.922f,.822f);
    private static readonly Color BookLeather = new Color(.235f,.125f,.09f);
    private static readonly Color BookMuted = new Color(.45f,.34f,.23f);
    private BookWord[] bookWords = Array.Empty<BookWord>();
    private BookChapter[] bookChapters = Array.Empty<BookChapter>();
    private readonly List<int> dictionaryResults = new List<int>();
    private readonly List<Button> alphabetButtons = new List<Button>();
    private readonly List<Button> chapterButtons = new List<Button>();
    private readonly Button[] wordButtons = new Button[6];
    private TMP_InputField dictionarySearch;
    private TMP_Text dictionaryCount, dictionaryFolio, wordHeading, wordMeaning, wordInformation;
    private TMP_Text chapterPeriod, chapterHeading, chapterBody, chapterQuestion, chapterCredit, chapterFolio;
    private Button dictionaryPrevious, dictionaryNext, pronunciationButton, chapterPrevious, chapterNext;
    private Image chapterImage;
    private ScrollRect historyScroll;
    private Scrollbar historyScrollbar;
    private RectTransform bookTurn;
    private TMP_Text bookFolio;
    private int dictionaryPage, selectedWord = -1, chapterIndex;
    private string dictionaryLetter = "";
    private TMP_FontAsset bookFont;

    private void LoadBookContents()
    {
        var words=Resources.Load<TextAsset>("Ludoteca/Book/dictionary");
        var chapters=Resources.Load<TextAsset>("Ludoteca/Book/history");
        if(words!=null)bookWords=JsonUtility.FromJson<WordCollection>(words.text).entries ?? Array.Empty<BookWord>();
        Array.Sort(bookWords,(a,b)=>StringComparer.Create(CultureInfo.GetCultureInfo("es-MX"),true).Compare(a.spanish,b.spanish));
        if(chapters!=null)bookChapters=JsonUtility.FromJson<HistoryCollection>(chapters.text).chapters ?? Array.Empty<BookChapter>();
        // Dynamic glyphs retain nasal vowels and apostrophes absent from the game's static atlas.
        bookFont=TMP_FontAsset.CreateFontAsset(XunjuuTypography.Regular);
        bookFont.name="Ludoteca_Lectura_Dinamica";
        bookFont.atlasPopulationMode=AtlasPopulationMode.Dynamic;
        bookFont.isMultiAtlasTexturesEnabled=true;
    }

    private void DecorateAsBook(GameObject window, GameObject nav, GameObject content, GameObject top, GameObject footer)
    {
        browserRoot.GetComponent<Image>().color=new Color(.055f,.038f,.027f);
        window.GetComponent<Image>().color=BookLeather;
        nav.GetComponent<Image>().color=BookLeather;
        top.GetComponent<Image>().color=BookLeather;
        footer.GetComponent<Image>().color=BookLeather;
        var headerRule=Panel(top.transform,"Filete_Dorado",new Color(.75f,.49f,.20f,.85f));
        SetRect(headerRule.GetComponent<RectTransform>(),new Vector2(.025f,.025f),new Vector2(.975f,.045f));
        headerRule.GetComponent<Image>().raycastTarget=false;
        CreateDiamond(top.transform,new Vector2(.62f,.49f),27f,Gold,BookLeather);
        CreateDiamond(top.transform,new Vector2(.592f,.49f),14f,TextileGrana,BookLeather);
        CreateDiamond(top.transform,new Vector2(.648f,.49f),14f,ForestGreenLight,BookLeather);
        content.GetComponent<Image>().sprite=LoadPhoto("Ludoteca/Book/papel");
        content.GetComponent<Image>().color=Color.white;
        // Page edges, cloth binding, gutter and fine rules are lightweight native graphics.
        for(int i=0;i<4;i++)
        {
            var edge=Panel(window.transform,"Canto_De_Hojas_"+i,new Color(.72f+i*.035f,.60f+i*.04f,.41f+i*.06f));
            SetRect(edge.GetComponent<RectTransform>(),new Vector2(.205f,.039f-i*.003f),new Vector2(.994f-i*.002f,.044f-i*.003f));
            edge.GetComponent<Image>().raycastTarget=false;edge.transform.SetAsFirstSibling();
        }
        var grain=Panel(nav.transform,"Tela_Del_Lomo",new Color(.57f,.35f,.19f,.20f));
        SetRect(grain.GetComponent<RectTransform>(),new Vector2(.945f,0),Vector2.one);
        grain.GetComponent<Image>().raycastTarget=false;
        var spine=Panel(content.transform,"Lomo_Encuadernado",new Color(.34f,.20f,.10f,.22f));
        SetRect(spine.GetComponent<RectTransform>(),Vector2.zero,new Vector2(.012f,1));
        spine.GetComponent<Image>().raycastTarget=false;spine.transform.SetAsFirstSibling();
        var gutter=Panel(contentOrnaments.transform,"Pliegue_Central",new Color(.40f,.28f,.16f,.08f));
        SetRect(gutter.GetComponent<RectTransform>(),new Vector2(.498f,.07f),new Vector2(.502f,.815f));gutter.GetComponent<Image>().raycastTarget=false;
        foreach(float x in new[]{.061f,.937f})
        {
            CreateDiamond(contentOrnaments.transform,new Vector2(x,.803f),8f,GoldDark,BookPaper);
            CreateDiamond(contentOrnaments.transform,new Vector2(x,.047f),8f,GoldDark,BookPaper);
        }
        pageOverline.text="DYANATR’O     /     LIBRO DE MEMORIA Y APRENDIZAJE";
        pageOverline.color=BookMuted;pageSubtitle.color=BookMuted;
        bookFolio=BookLabel(contentOrnaments.transform,"",16,new Vector2(.78f,.013f),new Vector2(.96f,.043f),TextAlignmentOptions.Right);
        var turn=Panel(content.transform,"Paso_De_Pagina",new Color(.35f,.23f,.12f,.08f));
        bookTurn=turn.GetComponent<RectTransform>();SetRect(bookTurn,new Vector2(.02f,.05f),new Vector2(.025f,.98f));
        turn.GetComponent<Image>().raycastTarget=false;turn.SetActive(false);
        foreach(var label in top.GetComponentsInChildren<TMP_Text>())
            if(label.text=="DYANATR’O   /   MEMORIA, TERRITORIO Y APRENDIZAJE")label.text="UN LIBRO PARA EXPLORAR, ESCUCHAR Y JUGAR";
        foreach(var label in nav.GetComponentsInChildren<TMP_Text>())
        {
            if(label.text=="EXPLORA LA CULTURA")label.text="ÍNDICE DEL LIBRO";
            if(label.text=="08 ESPACIOS  ·  03 MINIJUEGOS")label.text="08 CAPÍTULOS  ·  03 JUEGOS";
        }
        foreach(var pair in navigationImages)
        {
            var image=pair.Value;image.color=BookLeather;
            var corners=image.GetComponent<XunjuuRoundedImage>();if(corners!=null)corners.CornerRadius=3;
        }
    }

    private TMP_Text BookLabel(Transform parent,string value,int size,Vector2 min,Vector2 max,TextAlignmentOptions alignment=TextAlignmentOptions.TopLeft)
    {
        var text=Text(parent,value,size,TextAnchor.UpperLeft,BookInk);
        SetRect(text.rectTransform,min,max);text.alignment=alignment;
        if(bookFont!=null)text.font=bookFont;
        text.margin=new Vector4(3,2,3,2);
        return text;
    }

    private Button BookButton(Transform parent,string value,Vector2 min,Vector2 max,UnityEngine.Events.UnityAction action,Color color)
    {
        var button=Button(parent,value,Vector2.zero,Vector2.one,action,color);
        SetRect(button.GetComponent<RectTransform>(),min,max);
        var image=button.GetComponent<XunjuuRoundedImage>();if(image!=null)image.CornerRadius=4;
        var text=button.GetComponentInChildren<TMP_Text>();text.fontSize=19;
        text.margin=new Vector4(12,5,12,5);if(bookFont!=null)text.font=bookFont;
        return button;
    }

    private GameObject BookSection(Transform parent,string name)
    {
        var root=new GameObject(name,typeof(RectTransform));root.transform.SetParent(parent,false);
        SetRect(root.GetComponent<RectTransform>(),new Vector2(.045f,.065f),new Vector2(.955f,.81f));
        return root;
    }

    private GameObject BuildDictionaryBook(Transform parent)
    {
        var root=BookSection(parent,"Diccionario_Interactivo");
        var leftPaper=Panel(root.transform,"Indice_De_Palabras",new Color(.997f,.971f,.909f,.55f));
        SetRect(leftPaper.GetComponent<RectTransform>(),new Vector2(.007f,.002f),new Vector2(.49f,.738f));
        leftPaper.GetComponent<Image>().raycastTarget=false;
        var rightPaper=Panel(root.transform,"Ficha_De_Palabra",new Color(.997f,.971f,.909f,.62f));
        SetRect(rightPaper.GetComponent<RectTransform>(),new Vector2(.525f,.002f),new Vector2(.992f,.738f));
        rightPaper.GetComponent<Image>().raycastTarget=false;
        var rightRule=Panel(rightPaper.transform,"Filete_De_Ficha",ForestGreen);
        SetRect(rightRule.GetComponent<RectTransform>(),new Vector2(.018f,.07f),new Vector2(.025f,.92f));
        rightRule.GetComponent<Image>().raycastTarget=false;
        var search=Panel(root.transform,"Buscar_Palabra",new Color(1,.99f,.95f,.85f));
        SetRect(search.GetComponent<RectTransform>(),new Vector2(.02f,.90f),new Vector2(.70f,.99f));
        AddOutline(search,GoldDark,1);
        var viewport=new GameObject("Campo_De_Texto",typeof(RectTransform),typeof(RectMask2D));viewport.transform.SetParent(search.transform,false);
        SetRect(viewport.GetComponent<RectTransform>(),new Vector2(.025f,.08f),new Vector2(.98f,.92f));
        var inputText=BookLabel(viewport.transform,"",23,Vector2.zero,Vector2.one,TextAlignmentOptions.MidlineLeft);
        var placeholder=BookLabel(viewport.transform,"Buscar en español o mazahua…",21,Vector2.zero,Vector2.one,TextAlignmentOptions.MidlineLeft);placeholder.color=BookMuted;
        dictionarySearch=search.AddComponent<TMP_InputField>();dictionarySearch.textViewport=viewport.GetComponent<RectTransform>();
        dictionarySearch.textComponent=(TextMeshProUGUI)inputText;dictionarySearch.placeholder=placeholder;
        dictionarySearch.lineType=TMP_InputField.LineType.SingleLine;dictionarySearch.characterLimit=80;
        dictionarySearch.onValueChanged.AddListener(_=>FilterDictionary());
        BookButton(root.transform,"LIMPIAR",new Vector2(.73f,.90f),new Vector2(.98f,.99f),()=>{dictionaryLetter="";dictionarySearch.SetTextWithoutNotify("");FilterDictionary();},ForestGreen);
        string[] alphabet={"TODAS","A","B","C","D","E","F","G","H","I","J","K","L","M","N","Ñ","O","P","Q","R","S","T","U","V","W","X","Y","Z"};
        for(int i=0;i<alphabet.Length;i++)
        {
            string letter=alphabet[i];int row=i/14,col=i%14;float x=.02f+col*.069f,y=.813f-row*.071f;
            var b=BookButton(root.transform,letter,new Vector2(x,y),new Vector2(x+.063f,y+.062f),()=>{dictionaryLetter=letter=="TODAS"?"":letter;dictionarySearch.SetTextWithoutNotify("");FilterDictionary();},BookLeather);
            b.GetComponentInChildren<TMP_Text>().fontSize=letter=="TODAS"?12:18;
            b.interactable=i==0||bookWords.Any(w=>DictionaryInitial(w.spanish)==letter);alphabetButtons.Add(b);
        }
        dictionaryCount=BookLabel(root.transform,"",17,new Vector2(.025f,.675f),new Vector2(.97f,.725f),TextAlignmentOptions.MidlineLeft);
        for(int i=0;i<wordButtons.Length;i++)
        {
            int slot=i;float y=.572f-i*.084f;
            var b=BookButton(root.transform,"",new Vector2(.02f,y),new Vector2(.47f,y+.077f),()=>SelectWordFromPage(slot),new Color(.93f,.875f,.765f));
            var label=b.GetComponentInChildren<TMP_Text>();label.alignment=TextAlignmentOptions.MidlineLeft;label.color=BookInk;
            var mark=Panel(b.transform,"Marca_De_Entrada",GoldDark);
            SetRect(mark.GetComponent<RectTransform>(),new Vector2(0,.08f),new Vector2(.008f,.92f));
            mark.GetComponent<Image>().raycastTarget=false;
            wordButtons[i]=b;
        }
        BookLabel(root.transform,"PALABRA EN MAZAHUA",16,new Vector2(.55f,.666f),new Vector2(.98f,.715f)).color=ForestGreen;
        wordHeading=BookLabel(root.transform,"",39,new Vector2(.55f,.53f),new Vector2(.98f,.65f));wordHeading.fontStyle=FontStyles.Bold;
        BookLabel(root.transform,"SIGNIFICADO EN ESPAÑOL",16,new Vector2(.55f,.49f),new Vector2(.98f,.525f)).color=BookMuted;
        wordMeaning=BookLabel(root.transform,"",27,new Vector2(.55f,.41f),new Vector2(.98f,.49f));wordMeaning.color=TextileGrana;
        pronunciationButton=BookButton(root.transform,"ESCUCHAR EN LA FUENTE",new Vector2(.55f,.315f),new Vector2(.98f,.40f),OpenWordPronunciation,ForestGreen);
        wordInformation=BookLabel(root.transform,"",18,new Vector2(.55f,.01f),new Vector2(.98f,.30f));
        dictionaryPrevious=BookButton(root.transform,"<",new Vector2(.02f,.005f),new Vector2(.105f,.073f),()=>TurnDictionary(-1),ForestGreen);
        dictionaryNext=BookButton(root.transform,">",new Vector2(.385f,.005f),new Vector2(.47f,.073f),()=>TurnDictionary(1),ForestGreen);
        dictionaryFolio=BookLabel(root.transform,"",17,new Vector2(.12f,.005f),new Vector2(.375f,.073f),TextAlignmentOptions.Center);
        FilterDictionary();return root;
    }

    // Search ignores case and combining accents. Original spelling remains intact in the entry.
    private static string DictionaryKey(string value)
    {
        var s=new StringBuilder();
        foreach(char c in (value??"").Normalize(NormalizationForm.FormD))
            if(CharUnicodeInfo.GetUnicodeCategory(c)!=UnicodeCategory.NonSpacingMark)s.Append(char.ToLowerInvariant(c));
        return s.ToString().Normalize(NormalizationForm.FormC);
    }
    private static string DictionaryInitial(string value)
    {
        string s=(value??"").Trim().ToUpperInvariant();
        return s.StartsWith("Ñ",StringComparison.Ordinal)?"Ñ":DictionaryKey(s).TrimStart('¿','¡','(', ' ').Substring(0,1).ToUpperInvariant();
    }
    private void FilterDictionary()
    {
        dictionaryPage=0;dictionaryResults.Clear();string query=DictionaryKey(dictionarySearch.text).Trim();
        for(int i=0;i<bookWords.Length;i++)
        {
            var w=bookWords[i];if(dictionaryLetter!=""&&DictionaryInitial(w.spanish)!=dictionaryLetter)continue;
            if(query!=""&&!DictionaryKey(w.spanish+" "+w.mazahua).Contains(query))continue;
            dictionaryResults.Add(i);
        }
        for(int i=0;i<alphabetButtons.Count;i++)
        {
            var b=alphabetButtons[i];string label=b.GetComponentInChildren<TMP_Text>().text;
            b.GetComponent<Image>().color=(label==dictionaryLetter||(label=="TODAS"&&dictionaryLetter==""))?ForestGreen:BookLeather;
        }
        RefreshDictionary();
        SelectDictionaryWord(dictionaryResults.Count>0?dictionaryResults[0]:-1);
    }
    private void TurnDictionary(int delta)
    {
        dictionaryPage=Mathf.Clamp(dictionaryPage+delta,0,Mathf.Max(0,(dictionaryResults.Count-1)/wordButtons.Length));
        RefreshDictionary();if(dictionaryResults.Count>0)SelectDictionaryWord(dictionaryResults[dictionaryPage*wordButtons.Length]);
    }
    private void RefreshDictionary()
    {
        int count=dictionaryResults.Count,pages=Mathf.Max(1,(count+5)/6);
        dictionaryCount.text=count+" palabras · índice por significado en español · "+bookWords.Length+" voces en el libro";
        dictionaryFolio.text=(dictionaryPage+1)+" / "+pages;
        dictionaryPrevious.interactable=dictionaryPage>0;dictionaryNext.interactable=dictionaryPage+1<pages;
        for(int i=0;i<wordButtons.Length;i++)
        {
            int index=dictionaryPage*6+i;var b=wordButtons[i];b.gameObject.SetActive(index<count);if(index>=count)continue;
            var w=bookWords[dictionaryResults[index]];b.GetComponentInChildren<TMP_Text>().text=w.spanish+"  ·  "+w.mazahua;
        }
    }
    private void SelectWordFromPage(int slot)
    {int i=dictionaryPage*6+slot;if(i<dictionaryResults.Count)SelectDictionaryWord(dictionaryResults[i]);}
    private void SelectDictionaryWord(int index)
    {
        selectedWord=index;bool found=index>=0&&index<bookWords.Length;
        pronunciationButton.interactable=found;
        if(!found){wordHeading.text="Sin coincidencias";wordMeaning.text="Prueba otra palabra";wordInformation.text="Puedes buscar sin acentos o volver a TODAS.";return;}
        var w=bookWords[index];wordHeading.text=w.mazahua;wordMeaning.text=w.spanish;
        wordInformation.text="<b>VOZ ORIGINAL · EN LÍNEA</b>\nAbre el navegador y requiere internet.\n\nVoz: "+w.speaker+".\n"+w.source+".\n\nGrafía de la fuente; variante local no especificada.";
        foreach(var b in wordButtons)
            if(b.gameObject.activeSelf)
            {
                bool active=b.GetComponentInChildren<TMP_Text>().text.StartsWith(w.spanish+"  ·  ",StringComparison.Ordinal);
                b.GetComponent<Image>().color=active?ForestGreen:new Color(.93f,.875f,.765f);
                b.GetComponentInChildren<TMP_Text>().color=active?BookPaper:BookInk;
            }
    }
    private void OpenWordPronunciation()
    {if(selectedWord>=0&&selectedWord<bookWords.Length)Application.OpenURL(bookWords[selectedWord].url);}

    private GameObject BuildHistoryBook(Transform parent)
    {
        var root=BookSection(parent,"Historia_En_Capitulos");
        BookLabel(root.transform,"UN PUEBLO, MUCHAS TRAYECTORIAS",18,new Vector2(.015f,.94f),new Vector2(.47f,1),TextAlignmentOptions.MidlineLeft).fontStyle=FontStyles.Bold;
        for(int i=0;i<bookChapters.Length;i++)
        {
            int chapter=i;float y=.86f-i*.058f;
            var b=BookButton(root.transform,bookChapters[i].period,new Vector2(.02f,y),new Vector2(.47f,y+.052f),()=>SelectHistoryChapter(chapter),new Color(.93f,.875f,.765f));
            var label=b.GetComponentInChildren<TMP_Text>();label.alignment=TextAlignmentOptions.MidlineLeft;label.fontSize=16;label.color=BookInk;
            var mark=Panel(b.transform,"Marca_Del_Capitulo",TextileGrana);
            SetRect(mark.GetComponent<RectTransform>(),new Vector2(0,.06f),new Vector2(.008f,.94f));
            mark.GetComponent<Image>().raycastTarget=false;
            chapterButtons.Add(b);
        }
        var art=new GameObject("Fotografia_Del_Capitulo",typeof(RectTransform),typeof(Image));art.transform.SetParent(root.transform,false);
        SetRect(art.GetComponent<RectTransform>(),new Vector2(.035f,.055f),new Vector2(.455f,.27f));chapterImage=art.GetComponent<Image>();chapterImage.preserveAspect=true;chapterImage.raycastTarget=false;
        BookLabel(root.transform,"Imágenes acreditadas en Galería",14,new Vector2(.02f,.007f),new Vector2(.47f,.05f),TextAlignmentOptions.Center);
        chapterPeriod=BookLabel(root.transform,"",16,new Vector2(.55f,.94f),new Vector2(.98f,1));chapterPeriod.color=TextileGrana;
        chapterHeading=BookLabel(root.transform,"",30,new Vector2(.55f,.805f),new Vector2(.98f,.94f));chapterHeading.fontStyle=FontStyles.Bold;
        var scrollRoot=new GameObject("Lectura_Desplazable",typeof(RectTransform),typeof(ScrollRect));scrollRoot.transform.SetParent(root.transform,false);
        SetRect(scrollRoot.GetComponent<RectTransform>(),new Vector2(.55f,.29f),new Vector2(.98f,.80f));
        var viewport=new GameObject("Recorte_Texto",typeof(RectTransform),typeof(Image),typeof(RectMask2D));viewport.transform.SetParent(scrollRoot.transform,false);SetRect(viewport.GetComponent<RectTransform>(),Vector2.zero,new Vector2(.947f,1));
        viewport.GetComponent<Image>().color=new Color(1,1,1,.015f);
        chapterBody=BookLabel(viewport.transform,"",23,Vector2.zero,Vector2.one);chapterBody.overflowMode=TextOverflowModes.Overflow;chapterBody.paragraphSpacing=14;
        var bodyRect=chapterBody.rectTransform;bodyRect.anchorMin=new Vector2(0,1);bodyRect.anchorMax=Vector2.one;bodyRect.pivot=new Vector2(.5f,1);bodyRect.sizeDelta=new Vector2(-8,0);bodyRect.anchoredPosition=Vector2.zero;
        chapterBody.gameObject.AddComponent<ContentSizeFitter>().verticalFit=ContentSizeFitter.FitMode.PreferredSize;
        historyScroll=scrollRoot.GetComponent<ScrollRect>();historyScroll.viewport=viewport.GetComponent<RectTransform>();historyScroll.content=bodyRect;historyScroll.horizontal=false;historyScroll.scrollSensitivity=34;historyScroll.movementType=ScrollRect.MovementType.Clamped;
        var track=Panel(scrollRoot.transform,"Marca_De_Lectura",new Color(.41f,.30f,.19f,.19f));
        SetRect(track.GetComponent<RectTransform>(),new Vector2(.97f,.02f),new Vector2(.987f,.98f));
        var handle=Panel(track.transform,"Posicion_De_Lectura",ForestGreen);
        historyScrollbar=track.AddComponent<Scrollbar>();historyScrollbar.targetGraphic=handle.GetComponent<Image>();
        historyScrollbar.handleRect=handle.GetComponent<RectTransform>();historyScrollbar.direction=Scrollbar.Direction.BottomToTop;
        historyScroll.verticalScrollbar=historyScrollbar;historyScroll.verticalScrollbarVisibility=ScrollRect.ScrollbarVisibility.Permanent;
        chapterQuestion=BookLabel(root.transform,"",18,new Vector2(.55f,.185f),new Vector2(.98f,.29f));chapterQuestion.color=TextileGrana;
        chapterCredit=BookLabel(root.transform,"",14,new Vector2(.55f,.095f),new Vector2(.98f,.185f));chapterCredit.color=BookMuted;
        chapterPrevious=BookButton(root.transform,"<",new Vector2(.55f,.005f),new Vector2(.615f,.08f),()=>SelectHistoryChapter(chapterIndex-1),ForestGreen);
        chapterNext=BookButton(root.transform,">",new Vector2(.915f,.005f),new Vector2(.98f,.08f),()=>SelectHistoryChapter(chapterIndex+1),ForestGreen);
        chapterFolio=BookLabel(root.transform,"",15,new Vector2(.62f,.005f),new Vector2(.70f,.08f),TextAlignmentOptions.Center);
        BookButton(root.transform,"FUENTE EN LÍNEA",new Vector2(.72f,.005f),new Vector2(.90f,.08f),()=>{if(bookChapters.Length>0)Application.OpenURL(bookChapters[chapterIndex].url);},BookLeather);
        SelectHistoryChapter(0);return root;
    }
    private void SelectHistoryChapter(int index)
    {
        if(bookChapters.Length==0)return;chapterIndex=Mathf.Clamp(index,0,bookChapters.Length-1);var chapter=bookChapters[chapterIndex];
        chapterPeriod.text=chapter.period;chapterHeading.text=chapter.title;chapterBody.text=chapter.body;
        chapterQuestion.text="PARA PENSAR\n"+chapter.question;chapterCredit.text=chapter.source;
        chapterImage.sprite=LoadPhoto(chapter.image);chapterFolio.text=(chapterIndex+1)+"/"+bookChapters.Length;
        chapterPrevious.interactable=chapterIndex>0;chapterNext.interactable=chapterIndex+1<bookChapters.Length;
        for(int i=0;i<chapterButtons.Count;i++)
        {
            bool active=i==chapterIndex;
            chapterButtons[i].GetComponent<Image>().color=active?ForestGreen:new Color(.93f,.875f,.765f);
            chapterButtons[i].GetComponentInChildren<TMP_Text>().color=active?BookPaper:BookInk;
        }
        Canvas.ForceUpdateCanvases();historyScroll.StopMovement();historyScroll.verticalNormalizedPosition=1;
    }

    private void OnDestroy()
    {
        // Sprites are created from shared Resources textures; only these instances are owned here.
        foreach(var sprite in photoSprites.Values)if(sprite!=null)Destroy(sprite);
        if(bookFont!=null)
        {
            foreach(var texture in bookFont.atlasTextures)if(texture!=null)Destroy(texture);
            if(bookFont.material!=null)Destroy(bookFont.material);Destroy(bookFont);
        }
    }
}
