using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Native vector stroke matching the browser's round-joined paper snake.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class PaperSnakeStroke : MaskableGraphic
{
    private readonly List<Vector2> points = new List<Vector2>();
    private float unit = 1f;
    public void SetPath(IReadOnlyList<Vector2> source,float boardUnit)
    {
        bool changed=points.Count!=source.Count || !Mathf.Approximately(unit,boardUnit);
        if(!changed)for(int i=0;i<source.Count;i++)if((points[i]-source[i]).sqrMagnitude>.000001f){changed=true;break;}
        if(!changed)return;
        points.Clear();for(int i=0;i<source.Count;i++)points.Add(source[i]);
        unit=boardUnit;raycastTarget=false;SetVerticesDirty();
    }
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();if(points.Count==0)return;
        // A shallow paper shadow, then a shared white outline and green interior.
        Stroke(mesh,23.5f*unit,new Color(.46f,.39f,.30f,.035f),new Vector2(0,-5*unit));
        Stroke(mesh,22.5f*unit,new Color(.46f,.39f,.30f,.055f),new Vector2(0,-4*unit));
        Stroke(mesh,21.5f*unit,new Color(1,.992f,.945f),Vector2.zero);
        Stroke(mesh,18.5f*unit,new Color(.545f,.651f,.322f),Vector2.zero);
        // Subtle segment colour and a thin upper highlight, without separate white rings.
        for(int i=points.Count-1;i>0;i--)
        {
            float radius=(i==points.Count-1?15f:18.5f)*unit;
            Disk(mesh,points[i],radius,i%2==1?new Color(.569f,.675f,.345f):new Color(.529f,.639f,.298f),true);
            if(i<points.Count-1)Arc(mesh,points[i]+new Vector2(-unit,unit),radius-3*unit,new Color(.72f,.785f,.52f,.38f));
        }
    }
    private void Stroke(VertexHelper mesh,float radius,Color colour,Vector2 offset)
    {
        for(int i=1;i<points.Count;i++)
        {
            Vector2 a=points[i-1]+offset,b=points[i]+offset,d=b-a;
            if(d.sqrMagnitude<.0001f)continue;
            Vector2 normal=new Vector2(-d.y,d.x).normalized*radius;
            Quad(mesh,a+normal,b+normal,b-normal,a-normal,colour);
        }
        for(int i=0;i<points.Count;i++)Disk(mesh,points[i]+offset,radius,colour,true);
    }
    private static void Quad(VertexHelper mesh,Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color colour)
    {
        int n=mesh.currentVertCount;
        mesh.AddVert(a,colour,Vector2.zero);mesh.AddVert(b,colour,Vector2.zero);
        mesh.AddVert(c,colour,Vector2.zero);mesh.AddVert(d,colour,Vector2.zero);
        mesh.AddTriangle(n,n+1,n+2);mesh.AddTriangle(n,n+2,n+3);
    }
    private void Disk(VertexHelper mesh,Vector2 center,float radius,Color colour,bool feather)
    {
        const int steps=48;int n=mesh.currentVertCount;
        mesh.AddVert(center,colour,Vector2.zero);
        for(int i=0;i<=steps;i++){float a=i*Mathf.PI*2/steps;mesh.AddVert(center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius,colour,Vector2.zero);}
        for(int i=0;i<steps;i++)mesh.AddTriangle(n,n+1+i,n+2+i);
        if(!feather)return;
        float aa=.65f/Mathf.Max(.1f,canvas==null?1:canvas.scaleFactor);int edge=mesh.currentVertCount;
        var transparent=colour;transparent.a=0;
        for(int i=0;i<=steps;i++)
        {
            float a=i*Mathf.PI*2/steps;var direction=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
            mesh.AddVert(center+direction*radius,colour,Vector2.zero);
            mesh.AddVert(center+direction*(radius+aa),transparent,Vector2.zero);
        }
        for(int i=0;i<steps;i++){int p=edge+i*2;mesh.AddTriangle(p,p+1,p+2);mesh.AddTriangle(p+1,p+3,p+2);}
    }
    private void Arc(VertexHelper mesh,Vector2 center,float radius,Color colour)
    {
        const int steps=18;float thickness=.6f*unit;
        for(int i=0;i<steps;i++)
        {
            float a=Mathf.Lerp(Mathf.PI*.4f,Mathf.PI*.95f,i/(float)steps),b=Mathf.Lerp(Mathf.PI*.4f,Mathf.PI*.95f,(i+1)/(float)steps);
            Vector2 da=new Vector2(Mathf.Cos(a),Mathf.Sin(a)),db=new Vector2(Mathf.Cos(b),Mathf.Sin(b));
            Quad(mesh,center+da*(radius-thickness),center+da*(radius+thickness),center+db*(radius+thickness),center+db*(radius-thickness),colour);
        }
    }
}
