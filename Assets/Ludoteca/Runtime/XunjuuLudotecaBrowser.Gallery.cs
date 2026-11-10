using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// La galería comparte el navegador, sus recursos y el tiempo sin escala del juego pausado.
public sealed partial class XunjuuLudotecaBrowser
{
    private sealed class GalleryEntry
    {
        public readonly string Kind, Title, Description, Credit;
        public string Resource, SourceUrl;
        public readonly Sprite Art;
        public readonly Color Accent;

        public GalleryEntry(string kind, string title, string description, string credit, Sprite art, Color accent)
        {
            Kind=kind; Title=title; Description=description; Credit=credit; Art=art; Accent=accent;
        }
    }

    private sealed class GalleryView
    {
        public RectTransform Rect;
        public Button Button;
        public GameObject Front, Back;
        public Image Art, Accent;
        public TMP_Text Kind, Folio, Title, BackTitle, Description, Credit;
        public Coroutine Flip;
        public bool ShowingBack;
    }

    private GalleryEntry[] galleryEntries;
    private readonly GalleryView[] galleryViews=new GalleryView[2];
    private GameObject galleryToolbar;
    private TMP_Text galleryPageLabel;
    private Button galleryPrevious, galleryNext;
    private int galleryPage;
    private bool galleryFullMode;

    private GameObject BuildInteractiveGallery(Transform parent, Sprite clothing, Sprite dance, Sprite milpa)
    {
        var data=Resources.Load<TextAsset>("Ludoteca/Book/gallery");
        var photos=data!=null?JsonUtility.FromJson<PhotoCollection>(data.text).entries:null;
        var entries=new System.Collections.Generic.List<GalleryEntry>();
        if(photos!=null)foreach(var photo in photos)
        {
            var entry=new GalleryEntry("ARCHIVO FOTOGRÁFICO",photo.title,photo.description,photo.credit,null,
                entries.Count%3==0?TextileGrana:entries.Count%3==1?TextileBlue:ForestGreen);
            entry.Resource=photo.resource;entry.SourceUrl=photo.sourceUrl;entries.Add(entry);
        }
        galleryEntries=entries.ToArray();

        var root=new GameObject("Galeria_Multimedia",typeof(RectTransform));
        root.transform.SetParent(parent,false);
        SetRect(root.GetComponent<RectTransform>(),new Vector2(.04f,.08f),new Vector2(.96f,.78f));

        galleryToolbar=Panel(root.transform,"Controles_Galeria",new Color(.97f,.94f,.88f,1f));
        SetRect(galleryToolbar.GetComponent<RectTransform>(),new Vector2(.035f,.84f),new Vector2(.965f,.985f));
        AddOutline(galleryToolbar,ParchmentShade,1f);
        TextBlock(galleryToolbar.transform,"ÁLBUM CULTURAL · 20 FOTOGRAFÍAS",17,
            new Vector2(.43f,.5f),new Vector2(560f,40f),TextAnchor.MiddleCenter,GoldDark).fontStyle=FontStyles.Bold;
        galleryPrevious=Button(galleryToolbar.transform,"ANTERIOR",new Vector2(.08f,.5f),new Vector2(160f,48f),()=>ChangeGalleryPage(-1),ForestGreen);
        galleryNext=Button(galleryToolbar.transform,"SIGUIENTE",new Vector2(.91f,.5f),new Vector2(160f,48f),()=>ChangeGalleryPage(1),ForestGreen);
        galleryPageLabel=TextBlock(galleryToolbar.transform,"01 / 05",20,new Vector2(.76f,.5f),new Vector2(110f,40f),TextAnchor.MiddleCenter,TextileBlue);
        galleryPageLabel.fontStyle=FontStyles.Bold;

        for(int i=0;i<galleryViews.Length;i++)galleryViews[i]=CreateGalleryView(root.transform,i);
        RefreshGalleryPage();
        return root;
    }

    private GalleryView CreateGalleryView(Transform parent,int slot)
    {
        int selected=slot;
        var card=new GameObject("Boton_Ficha_"+slot,typeof(RectTransform),typeof(XunjuuRoundedImage),typeof(Button));
        card.transform.SetParent(parent,false);
        var rect=card.GetComponent<RectTransform>();
        rect.anchorMin=rect.anchorMax=new Vector2(.27f+slot*.46f,.46f);
        rect.sizeDelta=new Vector2(560f,390f);
        rect.anchoredPosition=Vector2.zero;
        var background=card.GetComponent<Image>();background.color=new Color(.98f,.95f,.88f);
        AddOutline(card,GoldDark,2f);
        var shadow=card.AddComponent<Shadow>();
        shadow.effectColor=new Color(.20f,.12f,.07f,.12f);
        shadow.effectDistance=new Vector2(0,-6f);
        var button=card.GetComponent<Button>();button.transition=Selectable.Transition.None;
        button.onClick.AddListener(()=>FlipGalleryCard(selected));

        var view=new GalleryView{Rect=rect,Button=button};
        view.Front=Panel(card.transform,"Anverso",new Color(.984f,.959f,.897f));
        view.Front.GetComponent<Image>().raycastTarget=false;
        view.Accent=Panel(view.Front.transform,"Banda_Tipo",Gold).GetComponent<Image>();
        SetRect(view.Accent.rectTransform,new Vector2(.02f,.99f),new Vector2(.98f,1));
        view.Accent.raycastTarget=false;
        view.Kind=BookLabel(view.Front.transform,"",16,new Vector2(.06f,.885f),new Vector2(.80f,.967f),TextAlignmentOptions.MidlineLeft);
        view.Kind.color=TextileBlue;
        view.Kind.fontStyle=FontStyles.Bold;
        view.Folio=BookLabel(view.Front.transform,"",17,new Vector2(.80f,.885f),new Vector2(.94f,.967f),TextAlignmentOptions.MidlineRight);
        view.Folio.color=GoldDark;
        var artPlate=Panel(view.Front.transform,"Marco_Imagen",new Color(.93f,.89f,.80f,1f));
        SetRect(artPlate.GetComponent<RectTransform>(),new Vector2(.065f,.23f),new Vector2(.935f,.88f));
        artPlate.GetComponent<Image>().raycastTarget=false;
        AddOutline(artPlate,ParchmentShade,1f);
        var art=new GameObject("Imagen",typeof(RectTransform),typeof(Image));
        art.transform.SetParent(artPlate.transform,false);
        SetRect(art.GetComponent<RectTransform>(),new Vector2(.025f,.025f),new Vector2(.975f,.975f));
        view.Art=art.GetComponent<Image>();view.Art.preserveAspect=true;view.Art.raycastTarget=false;
        view.Title=TextBlock(view.Front.transform,"",27,new Vector2(.5f,.145f),new Vector2(500,57),TextAnchor.MiddleCenter,BookInk);
        view.Title.fontStyle=FontStyles.Bold;
        var captionRule=Panel(view.Front.transform,"Filete_Del_Pie",new Color(.52f,.38f,.22f,.30f));
        SetRect(captionRule.GetComponent<RectTransform>(),new Vector2(.14f,.222f),new Vector2(.86f,.227f));
        captionRule.GetComponent<Image>().raycastTarget=false;
        TextBlock(view.Front.transform,"TOCA PARA LEER",16,new Vector2(.5f,.035f),new Vector2(470,28),TextAnchor.MiddleCenter,ForestGreen);

        view.Back=Panel(card.transform,"Reverso",new Color(.99f,.97f,.91f,1f));
        view.Back.GetComponent<Image>().raycastTarget=false;
        var backStripe=Panel(view.Back.transform,"Banda_Reverso",ForestGreen).GetComponent<Image>();
        SetRect(backStripe.rectTransform,new Vector2(0,.965f),Vector2.one);backStripe.raycastTarget=false;
        TextBlock(view.Back.transform,"ÁLBUM CULTURAL  ·  DYANATR’O",17,new Vector2(.5f,.91f),new Vector2(500,32),TextAnchor.MiddleCenter,ForestGreen).fontStyle=FontStyles.Bold;
        view.BackTitle=TextBlock(view.Back.transform,"",29,new Vector2(.5f,.79f),new Vector2(500,58),TextAnchor.MiddleCenter,GoldDark);
        view.BackTitle.fontStyle=FontStyles.Bold;
        CreateRule(view.Back.transform,.69f,ParchmentShade);
        view.Description=TextBlock(view.Back.transform,"",23,new Vector2(.5f,.46f),new Vector2(480,190),TextAnchor.MiddleCenter,ForestDeep);
        view.Credit=TextBlock(view.Back.transform,"",16,new Vector2(.5f,.17f),new Vector2(480,62),TextAnchor.MiddleCenter,GoldDark);
        view.Credit.enableAutoSizing=true;view.Credit.fontSizeMin=13;view.Credit.fontSizeMax=16;
        BookButton(view.Back.transform,"FUENTE Y LICENCIA",new Vector2(.16f,.015f),new Vector2(.84f,.09f),()=>OpenGallerySource(selected),BookLeather);

        view.Back.SetActive(false);
        return view;
    }

    private void SetGalleryMode(bool fullGallery)
    {
        galleryPage=0;
        galleryFullMode=fullGallery;
        galleryToolbar.SetActive(fullGallery);
        RefreshGalleryPage();
    }

    private void ChangeGalleryPage(int direction)
    {
        galleryPage=Mathf.Clamp(galleryPage+direction,0,(galleryEntries.Length-1)/galleryViews.Length);
        RefreshGalleryPage();
    }

    private void RefreshGalleryPage()
    {
        int total=(galleryEntries.Length+galleryViews.Length-1)/galleryViews.Length;
        galleryPageLabel.text=(galleryPage+1).ToString("00")+" / "+total.ToString("00");
        galleryPrevious.interactable=galleryPage>0;
        galleryNext.interactable=galleryPage<total-1;
        for(int i=0;i<galleryViews.Length;i++)
        {
            GalleryView view=galleryViews[i];
            if(view.Flip!=null){StopCoroutine(view.Flip);view.Flip=null;}
            view.Rect.localScale=Vector3.one;
            int entryIndex=galleryPage*galleryViews.Length+i;
            float x=entryIndex==galleryEntries.Length-1 && i==0 && galleryPage==total-1 ? .5f : .27f+i*.46f;
            view.Rect.anchorMin=view.Rect.anchorMax=new Vector2(x,galleryFullMode ? .43f : .46f);
            view.Rect.sizeDelta=new Vector2(560f,galleryFullMode?460f:390f);
            view.ShowingBack=false;
            view.Front.SetActive(true);view.Back.SetActive(false);
            view.Button.gameObject.SetActive(entryIndex<galleryEntries.Length);
            if(entryIndex>=galleryEntries.Length)continue;
            GalleryEntry entry=galleryEntries[entryIndex];
            view.Accent.color=entry.Accent;
            view.Kind.text=entry.Kind;
            view.Folio.text=(entryIndex+1).ToString("00")+" / "+galleryEntries.Length.ToString("00");
            view.Title.text=entry.Title;
            view.Art.sprite=entry.Art!=null?entry.Art:LoadPhoto(entry.Resource);
            view.Art.color=view.Art.sprite!=null?Color.white:ParchmentShade;
            view.BackTitle.text=entry.Title;
            view.Description.text=entry.Description;
            view.Credit.text=entry.Credit;
            view.Button.interactable=true;
        }
    }

    private void OpenGallerySource(int slot)
    {
        int index=galleryPage*galleryViews.Length+slot;
        if(index>=0 && index<galleryEntries.Length && !string.IsNullOrEmpty(galleryEntries[index].SourceUrl))Application.OpenURL(galleryEntries[index].SourceUrl);
    }

    private void FlipGalleryCard(int slot)
    {
        GalleryView view=galleryViews[slot];
        if(view.Flip!=null || !view.Button.gameObject.activeInHierarchy)return;
        if(XunjuuPresentationPreferences.ReducedMotion){view.ShowingBack=!view.ShowingBack;view.Front.SetActive(!view.ShowingBack);view.Back.SetActive(view.ShowingBack);return;}
        view.Flip=StartCoroutine(AnimateGalleryFlip(view,!view.ShowingBack));
    }

    private IEnumerator AnimateGalleryFlip(GalleryView view,bool revealBack)
    {
        view.Button.interactable=false;
        yield return AnimateGalleryWidth(view.Rect,1f,0f,.17f);
        view.Front.SetActive(!revealBack);
        view.Back.SetActive(revealBack);
        view.ShowingBack=revealBack;
        yield return AnimateGalleryWidth(view.Rect,0f,1f,.17f);
        view.Rect.localScale=Vector3.one;
        view.Button.interactable=true;
        view.Flip=null;
    }

    private static IEnumerator AnimateGalleryWidth(RectTransform rect,float from,float to,float duration)
    {
        float elapsed=0f;
        while(elapsed<duration)
        {
            elapsed+=Time.unscaledDeltaTime;
            float t=Mathf.SmoothStep(0f,1f,Mathf.Clamp01(elapsed/duration));
            rect.localScale=new Vector3(Mathf.Lerp(from,to,t),1f,1f);
            yield return null;
        }
        rect.localScale=new Vector3(to,1f,1f);
    }
}
