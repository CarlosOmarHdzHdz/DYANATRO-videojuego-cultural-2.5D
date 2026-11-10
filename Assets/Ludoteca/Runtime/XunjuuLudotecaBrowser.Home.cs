using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class XunjuuLudotecaBrowser
{
    private GameObject BuildLearningDashboard(Transform parent)
    {
        var root=BookSection(parent,"Ruta_De_Aprendizaje");
        BookLabel(root.transform,"VOLUMEN I   /   UN TERRITORIO PARA RECORDAR",16,new Vector2(.02f,.94f),new Vector2(.47f,.99f),TextAlignmentOptions.Center).color=BookMuted;
        BookLabel(root.transform,"Memoria\nmazahua",54,new Vector2(.025f,.70f),new Vector2(.47f,.93f),TextAlignmentOptions.Center).fontStyle=FontStyles.Bold;
        var artFrame=Panel(root.transform,"Marco_De_Portadilla",new Color(.89f,.81f,.65f));
        SetRect(artFrame.GetComponent<RectTransform>(),new Vector2(.057f,.266f),new Vector2(.438f,.686f));
        artFrame.GetComponent<Image>().raycastTarget=false;AddOutline(artFrame,GoldDark,1f);
        var art=new GameObject("Ilustracion_De_Portadilla",typeof(RectTransform),typeof(Image));art.transform.SetParent(root.transform,false);
        SetRect(art.GetComponent<RectTransform>(),new Vector2(.067f,.278f),new Vector2(.428f,.674f));
        var image=art.GetComponent<Image>();image.sprite=LoadPhoto("Ludoteca/Gallery/vestimenta_mazahua");image.preserveAspect=true;image.raycastTarget=false;
        BookLabel(root.transform,"Quexquémetl · Amantlali · CC BY-SA 4.0",13,new Vector2(.02f,.23f),new Vector2(.47f,.275f),TextAlignmentOptions.Center).color=BookMuted;
        BookLabel(root.transform,"Abre sus páginas, escucha las palabras\ny descubre los saberes de una cultura viva.",22,new Vector2(.025f,.105f),new Vector2(.47f,.22f),TextAlignmentOptions.Center);
        BookLabel(root.transform,"LUDOTECA DIGITAL  /  DYANATR’O",15,new Vector2(.025f,.025f),new Vector2(.47f,.08f),TextAlignmentOptions.Center).color=TextileGrana;
        BookLabel(root.transform,"Elige por dónde empezar",32,new Vector2(.55f,.88f),new Vector2(.98f,.98f)).fontStyle=FontStyles.Bold;
        BookLabel(root.transform,"Cada separador abre un capítulo. Puedes volver\nal índice cuando quieras y avanzar a tu ritmo.",20,new Vector2(.55f,.75f),new Vector2(.98f,.87f));
        BookIndexEntry(root.transform,"01","Historia y cultura","Once capítulos para situar el pasado y el presente.",.60f,Page.Culture,TextileGrana);
        BookIndexEntry(root.transform,"02","Álbum cultural","Veinte fotografías, sus contextos y sus creadoras.",.44f,Page.Gallery,TextileBlue);
        BookIndexEntry(root.transform,"03","Palabras con voz",bookWords.Length+" palabras, índice A–Z y pronunciación en la fuente.",.28f,Page.Language,ForestGreen);
        BookIndexEntry(root.transform,"04","Aprender jugando","Memorama, sopa de letras y quiz para practicar.",.12f,Page.MiniGame,BookLeather);
        BookLabel(root.transform,"También encontrarás fauna, herbolaria y evaluación\nen los separadores del lomo.",17,new Vector2(.55f,.005f),new Vector2(.98f,.09f)).color=BookMuted;
        return root;
    }

    private void BookIndexEntry(Transform parent,string number,string title,string detail,float y,Page page,Color accent)
    {
        var b=BookButton(parent,"",new Vector2(.55f,y),new Vector2(.98f,y+.135f),()=>ShowPage(page),new Color(.94f,.875f,.74f,.60f));
        var rule=Panel(b.transform,"Separador",accent);SetRect(rule.GetComponent<RectTransform>(),Vector2.zero,new Vector2(.012f,1));rule.GetComponent<Image>().raycastTarget=false;
        BookLabel(b.transform,number,24,new Vector2(.04f,.17f),new Vector2(.15f,.84f),TextAlignmentOptions.Center).color=accent;
        BookLabel(b.transform,title,24,new Vector2(.19f,.47f),new Vector2(.90f,.94f)).fontStyle=FontStyles.Bold;
        BookLabel(b.transform,detail,17,new Vector2(.19f,.03f),new Vector2(.90f,.46f));
        BookLabel(b.transform,">",27,new Vector2(.91f,.18f),new Vector2(.98f,.82f),TextAlignmentOptions.Center).color=accent;
    }
}
