using UnityEngine;
using UnityEngine.UI;

// A single, cached UI mesh keeps the woven bag crisp at every screen size.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class XunjuuMorralGraphic : MaskableGraphic
{
    [SerializeField] private bool compact;
    public bool Compact { get => compact; set { compact = value; SetVerticesDirty(); } }
    private static readonly Color Leather = new Color(.25f, .14f, .08f);
    private static readonly Color Thread = new Color(.85f, .68f, .42f);
    private static readonly Color[] Yarns = {
        new Color(.69f,.20f,.29f), new Color(.86f,.58f,.22f),
        new Color(.21f,.48f,.43f), new Color(.32f,.48f,.63f)
    };

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Vector2 scale = compact ? rectTransform.rect.size / new Vector2(100, 100)
            : rectTransform.rect.size / new Vector2(1440, 1000);
        if (compact) { DrawIcon(mesh, scale); return; }

        // The shoulder strap is behind the fabric body, rather than over the contents.
        for (int i = 0; i < 48; i++)
        {
            float a = Mathf.PI * i / 48, b = Mathf.PI * (i + 1) / 48;
            Vector2 p = new Vector2(Mathf.Cos(a) * 460, 345 + Mathf.Sin(a) * 158);
            Vector2 q = new Vector2(Mathf.Cos(b) * 460, 345 + Mathf.Sin(b) * 158);
            Line(mesh, p, q, 32, Leather, scale);
            if (i % 2 == 0) Line(mesh, p + Vector2.up * 7, q + Vector2.up * 7, 2, Thread, scale);
        }
        Vector2[] body = {
            new Vector2(-610,415),new Vector2(610,415),new Vector2(656,408),new Vector2(689,372),
            new Vector2(704,310),new Vector2(714,-300),new Vector2(702,-370),new Vector2(672,-414),
            new Vector2(620,-440),new Vector2(-620,-440),new Vector2(-672,-414),new Vector2(-702,-370),
            new Vector2(-714,-300),new Vector2(-704,310),new Vector2(-689,372),new Vector2(-656,408)
        };
        Polygon(mesh, body, Leather, scale);
        for (int i = 0; i < body.Length; i++) body[i] = Vector2.Scale(body[i], new Vector2(.985f,.976f));
        Polygon(mesh, body, new Color(.48f,.34f,.22f), scale);

        // Low contrast warp and weft. It is decoration only and never receives clicks.
        for (float y = -418; y < 402; y += 8)
            Line(mesh, new Vector2(-660,y), new Vector2(660,y), .65f, new Color(.81f,.66f,.44f,.14f), scale);
        for (float x = -660; x <= 660; x += 9)
            Line(mesh, new Vector2(x,-418), new Vector2(x,402), .65f, new Color(.12f,.07f,.04f,.13f), scale);
        for (int i = 0; i < body.Length; i++)
            Seam(mesh, body[i] * .972f, body[(i + 1) % body.Length] * .972f, scale);

        // Folded opening, woven edging and two brass strap loops.
        Quad(mesh, new Vector2(0,362), new Vector2(1308,92), new Color(.29f,.18f,.11f), scale);
        Line(mesh, new Vector2(-645,312), new Vector2(645,312), 6, Leather, scale);
        Band(mesh, -668, -383, 68, 18, true, scale);
        Band(mesh, 668, -383, 68, 18, true, scale);
        Band(mesh, 0, -419, 18, 38, false, scale);
        foreach (float x in new[] { -525f, 525f })
        {
            Quad(mesh, new Vector2(x,403), new Vector2(32,50), Leather, scale);
            Quad(mesh, new Vector2(x,409), new Vector2(24,24), Thread, scale);
            Quad(mesh, new Vector2(x,409), new Vector2(15,15), Leather, scale);
        }
    }

    private void DrawIcon(VertexHelper mesh, Vector2 scale)
    {
        for (int i=0;i<20;i++)
        {
            float a=Mathf.PI*i/20,b=Mathf.PI*(i+1)/20;
            Line(mesh,new Vector2(Mathf.Cos(a)*27,16+Mathf.Sin(a)*25),
                new Vector2(Mathf.Cos(b)*27,16+Mathf.Sin(b)*25),7,Leather,scale);
        }
        Polygon(mesh,new[]{new Vector2(-34,22),new Vector2(34,22),new Vector2(39,-29),
            new Vector2(30,-40),new Vector2(-30,-40),new Vector2(-39,-29)},new Color(.67f,.47f,.28f),scale);
        Quad(mesh,new Vector2(0,13),new Vector2(68,22),Leather,scale);
        for(int i=-1;i<=1;i++) Diamond(mesh,new Vector2(i*21,-15),8,Yarns[i+1],scale);
        Seam(mesh,new Vector2(-29,-33),new Vector2(29,-33),scale);
    }

    private static void Band(VertexHelper mesh,float x,float y,float step,int count,bool vertical,Vector2 scale)
    {
        for(int i=0;i<count;i++)
        {
            Vector2 at=vertical?new Vector2(x,y+i*44):new Vector2((i-(count-1)*.5f)*step,y);
            Diamond(mesh,at,vertical?12:6,Yarns[i%Yarns.Length],scale);
            Diamond(mesh,at,vertical?6:2.5f,Thread,scale);
        }
    }
    private static void Seam(VertexHelper mesh,Vector2 a,Vector2 b,Vector2 scale)
    {
        float length=Vector2.Distance(a,b);int count=Mathf.Max(1,Mathf.FloorToInt(length/14));
        for(int i=0;i<count;i++)Line(mesh,Vector2.Lerp(a,b,(i+.15f)/count),
            Vector2.Lerp(a,b,(i+.65f)/count),1.5f,Thread,scale);
    }
    private static void Diamond(VertexHelper mesh,Vector2 at,float r,Color color,Vector2 scale)
        => Polygon(mesh,new[]{at+Vector2.up*r,at+Vector2.right*r,at+Vector2.down*r,at+Vector2.left*r},color,scale);
    private static void Quad(VertexHelper mesh,Vector2 at,Vector2 size,Color color,Vector2 scale)
        => Polygon(mesh,new[]{at+new Vector2(-size.x,size.y)*.5f,at+size*.5f,
            at+new Vector2(size.x,-size.y)*.5f,at-size*.5f},color,scale);
    private static void Line(VertexHelper mesh,Vector2 a,Vector2 b,float width,Color color,Vector2 scale)
    {
        Vector2 n=new Vector2(-(b-a).y,(b-a).x).normalized*width*.5f;
        Polygon(mesh,new[]{a+n,b+n,b-n,a-n},color,scale);
    }
    private static void Polygon(VertexHelper mesh,Vector2[] points,Color color,Vector2 scale)
    {
        int first=mesh.currentVertCount;
        foreach(Vector2 p in points)mesh.AddVert(Vector2.Scale(p,scale),color,Vector2.zero);
        for(int i=1;i<points.Length-1;i++)mesh.AddTriangle(first,first+i,first+i+1);
    }
}
