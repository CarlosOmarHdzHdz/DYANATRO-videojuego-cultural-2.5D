using UnityEngine;
using UnityEngine.UI;

public sealed class XunjuuObjectiveGuide : MonoBehaviour
{
    private RectTransform needle;
    private Text destination,distance,heading;
    private string lastLabel;
    private int lastMeters=-1;
    private bool oriented,near;
    public static XunjuuObjectiveGuide Create(Transform parent)
    {
        var root=XunjuuInterfaceTheme.Panel(parent,"Guia_Objetivo",new Vector2(548,94),Vector2.zero,new Color(.035f,.075f,.063f,.97f));
        var rect=root.GetComponent<RectTransform>();rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,0);rect.anchoredPosition=new Vector2(0,26);
        root.GetComponent<XunjuuRoundedImage>().CornerRadius=22;
        var border=root.AddComponent<Outline>();border.effectColor=new Color(.79f,.62f,.34f,.6f);border.effectDistance=new Vector2(1,-1);
        var guide=root.AddComponent<XunjuuObjectiveGuide>();guide.Build();return guide;
    }
    private void Build()
    {
        XunjuuWayfindingGraphic.Create(transform,"Rosa_del_Camino",new Vector2(78,78),new Vector2(-222,0),XunjuuWayfindingGraphic.Symbol.Compass);
        needle=XunjuuWayfindingGraphic.Create(transform,"Direccion_Objetivo",new Vector2(52,52),new Vector2(-222,0),XunjuuWayfindingGraphic.Symbol.Needle).rectTransform;
        heading=XunjuuInterfaceTheme.Label(transform,"Estado_Guia","SIGUIENTE DESTINO",12,new Vector2(302,18),new Vector2(-18,26),XunjuuInterfaceTheme.Gold,TextAnchor.MiddleLeft);
        destination=XunjuuInterfaceTheme.Label(transform,"Destino","",20,new Vector2(302,44),new Vector2(-18,-5),XunjuuInterfaceTheme.Paper,TextAnchor.MiddleLeft);
        destination.resizeTextForBestFit=true;destination.resizeTextMinSize=17;destination.resizeTextMaxSize=20;
        var badge=XunjuuInterfaceTheme.Panel(transform,"Etiqueta_Distancia",new Vector2(94,62),new Vector2(211,0),new Color(.14f,.23f,.18f));
        XunjuuInterfaceTheme.Label(badge.transform,"Unidad","DISTANCIA",10,new Vector2(86,16),new Vector2(0,16),XunjuuInterfaceTheme.Muted);
        distance=XunjuuInterfaceTheme.Label(badge.transform,"Metros","",23,new Vector2(86,32),new Vector2(0,-8),XunjuuInterfaceTheme.Paper);
        distance.fontStyle=FontStyle.Bold;
    }
    public void Present(string label,float meters,Vector2 direction)
    {
        bool close=meters<=2.5f;int rounded=Mathf.Max(1,Mathf.CeilToInt(meters));
        if(lastLabel!=label){lastLabel=label;destination.text=label;}
        if(lastMeters!=rounded||near!=close)
        {
            lastMeters=rounded;near=close;distance.text=close?"AQUÍ":rounded+" m";
            heading.text=close?"ESTÁS CERCA":"SIGUIENTE DESTINO";
        }
        if(direction.sqrMagnitude<.0001f)return;
        Quaternion rotation=Quaternion.Euler(0,0,Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg-90);
        needle.localRotation=!oriented||XunjuuPresentationPreferences.ReducedMotion?rotation:
            Quaternion.Slerp(needle.localRotation,rotation,1-Mathf.Exp(-12*Time.unscaledDeltaTime));
        oriented=true;
    }
    private void OnDisable(){oriented=false;}
}
