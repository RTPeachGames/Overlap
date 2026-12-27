using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// One dynamic mesh for the stage, actors and interface. Text uses the canvas
// scaler too, so Unity rasterizes each face at the actual display resolution.
public sealed partial class ArcadeCanvas : Graphic
{
    private static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
    private static Color Alpha(Color c, float a) { c.a = a; return c; }
    private static readonly Color Ink = Hex(0x0B0B26), Night = Hex(0x171632), White = Hex(0xFFFAEE),
        Aqua = Hex(0x50FFE4), Pink = Hex(0xFF477E), Gold = Hex(0xFFCA42), Lilac = Hex(0xBFB9F6);
    private readonly List<Text> labels = new List<Text>();
    private readonly List<UIVertex> vertices = new List<UIVertex>(24000);
    private readonly List<int> indices = new List<int>(36000);
    private Font body, display;
    private int used;
    private float mid, width, time, scale;
    private float zoom=1, opacity=1;

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        mesh.AddUIVertexStream(vertices, indices);
    }

    private Vector2 Point(float x, float y) => new Vector2(x - mid, 450 - y)*zoom;

    private void Vertex(Vector2 p, Color c)
    {
        var v = UIVertex.simpleVert;
        v.position = Point(p.x, p.y);
        c.a *= opacity;
        v.color = c;
        vertices.Add(v);
    }

    private void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color top, Color bottom)
    {
        int i = vertices.Count;
        Vertex(a, top); Vertex(b, top); Vertex(c, bottom); Vertex(d, bottom);
        indices.Add(i); indices.Add(i+1); indices.Add(i+2);
        indices.Add(i); indices.Add(i+2); indices.Add(i+3);
    }

    private void Fill(float x,float y,float w,float h,Color top,Color bottom,float lean=0) =>
        Quad(new Vector2(x+lean,y),new Vector2(x+w+lean,y),new Vector2(x+w,y+h),new Vector2(x,y+h),top,bottom);

    private void Box(float x,float y,float w,float h,Color c,float lean=0) => Fill(x,y,w,h,c,c,lean);

    private void Line(float x,float y,float u,float v,float size,Color c)
    {
        Vector2 a = new Vector2(x,y), b = new Vector2(u,v);
        Vector2 n = Vector2.Perpendicular(b-a).normalized * (size*.5f);
        Quad(a-n,b-n,b+n,a+n,c,c);
    }

    private void Disc(float x,float y,float rx,float ry,Color center,Color edge,int count=32)
    {
        int start = vertices.Count;
        Vertex(new Vector2(x,y),center);
        for (int i=0; i<count; i++)
        {
            float t = i * (2*Mathf.PI/count);
            Vertex(new Vector2(x+rx*Mathf.Cos(t),y+ry*Mathf.Sin(t)),edge);
            indices.Add(start); indices.Add(start+i+1); indices.Add(start+1+(i+1)%count);
        }
    }

    private void Dot(float x,float y,float r,Color color) => Disc(x,y,r,r,color,color);
    private void Glow(float x,float y,float rx,float ry,Color c) => Disc(x,y,rx,ry,c,Alpha(c,0));

    private void Round(float x,float y,float w,float h,float r,Color c)
    {
        r = Mathf.Min(r, Mathf.Min(w,h)*.5f);
        Box(x+r,y,w-2*r,h,c);
        Box(x,y+r,r,h-2*r,c);
        Box(x+w-r,y+r,r,h-2*r,c);
        for (int i=0;i<4;i++)
        {
            float cx = i==0 || i==3 ? x+w-r : x+r;
            float cy = i<2 ? y+h-r : y+r;
            int first = vertices.Count;
            Vertex(new Vector2(cx,cy),c);
            for (int j=0;j<=5;j++)
            {
                float t = (i*5+j) * (Mathf.PI/10);
                Vertex(new Vector2(cx+r*Mathf.Cos(t),cy+r*Mathf.Sin(t)),c);
                if (j==0) continue;
                indices.Add(first); indices.Add(first+j); indices.Add(first+j+1);
            }
        }
    }

    private void Label(string value,float x,float y,int size,Color color,bool heavy=false)
    {
        if (used == labels.Count)
        {
            var item = new GameObject("Label",typeof(RectTransform)).AddComponent<Text>();
            item.transform.SetParent(transform,false);
            item.raycastTarget = false;
            item.horizontalOverflow = HorizontalWrapMode.Overflow;
            item.verticalOverflow = VerticalWrapMode.Overflow;
            item.alignment = TextAnchor.MiddleCenter;
            item.supportRichText = false;
            labels.Add(item);
        }
        var label = labels[used++];
        label.enabled = true;
        label.font = heavy ? display : body;
        label.fontSize = Mathf.RoundToInt(size*zoom);
        color.a *= opacity;
        label.color = color;
        label.text = value;
        label.rectTransform.anchoredPosition = Point(x,y);
    }

    private void Spark(float x,float y,float r,Color c)
    {
        Line(x-r,y,x+r,y,1.8f,c);
        Line(x,y-r*1.4f,x,y+r*1.4f,1.8f,c);
        Dot(x,y,r*.35f,c);
    }
}
