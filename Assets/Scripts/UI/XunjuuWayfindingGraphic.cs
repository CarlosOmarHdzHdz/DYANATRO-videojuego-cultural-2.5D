using UnityEngine;
using UnityEngine.UI;

// Small native meshes stay crisp without generating or enlarging a bitmap icon.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class XunjuuWayfindingGraphic : MaskableGraphic
{
    public enum Symbol { Compass, Needle, Seal }
    public Symbol Kind { get=>kind; set {kind=value;SetVerticesDirty();} }
    [SerializeField] private Symbol kind;
    private Vector2 scale;
    private static readonly Color Gold=new Color(.92f,.71f,.36f);
    private static readonly Color Cream=new Color(1,.94f,.75f);
    private static readonly Color Teal=new Color(.30f,.61f,.51f);
    public static XunjuuWayfindingGraphic Create(Transform parent,string name,Vector2 size,Vector2 at,Symbol symbol)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(XunjuuWayfindingGraphic));go.transform.SetParent(parent,false);
        XunjuuInterfaceTheme.Rect(go,size,at);var graphic=go.GetComponent<XunjuuWayfindingGraphic>();graphic.Kind=symbol;graphic.raycastTarget=false;return graphic;
    }
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();scale=rectTransform.rect.size/64f;
        if(kind==Symbol.Needle)
        {
            Poly(mesh,new Color(.01f,.025f,.02f,.9f),new Vector2(0,30),new Vector2(15,-12),new Vector2(0,-5),new Vector2(-15,-12));
            Poly(mesh,Gold,new Vector2(0,26),new Vector2(11,-8),new Vector2(0,-2),new Vector2(-11,-8));
            Poly(mesh,Cream,new Vector2(0,26),new Vector2(0,-2),new Vector2(-11,-8));
            Poly(mesh,Teal,new Vector2(-5,-11),new Vector2(0,-23),new Vector2(5,-11),Vector2.zero);
            Ring(mesh,Vector2.zero,3.5f,1.5f,Cream);return;
        }
        Ring(mesh,Vector2.zero,29,1.5f,new Color(.67f,.53f,.32f,.8f));
        Ring(mesh,Vector2.zero,25,.65f,new Color(.67f,.53f,.32f,.4f));
        for(int i=0;i<8;i++)
        {
            float angle=i*Mathf.PI/4;Vector2 direction=new Vector2(Mathf.Sin(angle),Mathf.Cos(angle));
            Line(mesh,direction*21,direction*(i%2==0?25:23),1,i%2==0?Gold:Teal);
            if(kind==Symbol.Seal)
            {
                Vector2 c=direction*14,n=new Vector2(-direction.y,direction.x);
                Poly(mesh,i%2==0?Gold:Teal,c+direction*6,c+n*3,c-direction*6,c-n*3);
            }
        }
        if(kind==Symbol.Seal)
        {
            Poly(mesh,Gold,new Vector2(0,7),new Vector2(7,0),new Vector2(0,-7),new Vector2(-7,0));
            Poly(mesh,Cream,new Vector2(0,3),new Vector2(3,0),new Vector2(0,-3),new Vector2(-3,0));
        }
    }
    private void Ring(VertexHelper mesh,Vector2 center,float radius,float thickness,Color color)
    {
        for(int i=0;i<48;i++)
        {
            float a=i*Mathf.PI/24,b=(i+1)*Mathf.PI/24;
            Vector2 u=new Vector2(Mathf.Cos(a),Mathf.Sin(a)),v=new Vector2(Mathf.Cos(b),Mathf.Sin(b));
            Poly(mesh,color,center+u*radius,center+v*radius,center+v*(radius-thickness),center+u*(radius-thickness));
        }
    }
    private void Line(VertexHelper mesh,Vector2 a,Vector2 b,float width,Color color)
    {
        Vector2 normal=new Vector2(-(b-a).y,(b-a).x).normalized*width*.5f;
        Poly(mesh,color,a+normal,b+normal,b-normal,a-normal);
    }
    private void Poly(VertexHelper mesh,Color color,params Vector2[] points)
    {
        int first=mesh.currentVertCount;foreach(var point in points)mesh.AddVert(Vector2.Scale(point,scale),color,Vector2.zero);
        for(int i=1;i<points.Length-1;i++)mesh.AddTriangle(first,first+i,first+i+1);
    }
}
