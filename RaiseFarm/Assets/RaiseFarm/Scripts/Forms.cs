using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

// Build faceted shapes into a single vertex-coloured batch per moving part.
namespace RaiseFarm
{
    public sealed class Forms
    {
        readonly List<Vector3> points = new();
        readonly List<Color32> colors = new();
        readonly List<int> indices = new();
        public static Material Paint;
        public static Color Ink(int hex) => new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);
        public void Tri(Vector3 a, Vector3 b, Vector3 c, Color color)
        {
            int i = points.Count;
            points.Add(a); points.Add(b); points.Add(c);
            colors.Add(color); colors.Add(color); colors.Add(color);
            indices.Add(i); indices.Add(i+1); indices.Add(i+2);
        }
        public void Turf(Vector3 a,Vector3 b,Vector3 c,Vector3 d, System.Func<Vector3,Color> color)
        {
            int start=points.Count;
            Quad(a,b,c,d,Color.white);
            for(int i=start;i<points.Count;i++) colors[i]=color(points[i]);
        }
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
        {
            Tri(a,b,c,color); Tri(c,d,a,color);
        }
        public void Box(Vector3 p, Vector3 size, Color color, Quaternion? rotation=null)
        {
            Quaternion q = rotation ?? Quaternion.identity;
            Vector3 x=q*Vector3.right*size.x*.5f, y=q*Vector3.up*size.y*.5f, z=q*Vector3.forward*size.z*.5f;
            void Face(Vector3 n,Vector3 u, Vector3 v) =>
                Quad(p+n-u-v,p+n+u-v,p+n+u+v,p+n-u+v,color);
            Face(x,y,z); Face(-x,z,y); Face(y,z,x); Face(-y,x,z); Face(z,x,y); Face(-z,y,x);
        }
        public void Bar(Vector3 a, Vector3 b, float width, Color color, float depth=0)
        {
            Box((a+b)/2,new(width,Vector3.Distance(a,b),depth==0?width:depth),color,Quaternion.FromToRotation(Vector3.up,b-a));
        }
        public void Tube(Vector3 a, Vector3 b, float r, float top, Color color, int sides=8, bool caps=true)
        {
            var q=Quaternion.FromToRotation(Vector3.up,b-a);
            Vector3 Ring(int i) => q * new Vector3(Cos(i*2*PI/sides),0,Sin(i*2*PI/sides));
            for(int i=0;i<sides;i++)
            {
                Vector3 u=Ring(i),v=Ring(i+1);
                Quad(a+r*u,b+top*u,b+top*v,a+r*v,color);
                if(caps){ Tri(a,a+r*u,a+r*v,color); Tri(b,b+top*v,b+top*u,color); }
            }
        }
        public void Oval(Vector3 p, Vector3 radius, Color color,int sides=8,int bands=5,Quaternion? rot=null)
        {
            var q=rot??Quaternion.identity;
            Vector3 Point(int i,int j)
            {
                float a=(i+.35f*(j%2))*2*PI/sides, b=PI*(j/(float)bands-.5f);
                return p+q*Vector3.Scale(radius,new(Cos(a)*Cos(b),Sin(b),Sin(a)*Cos(b)));
            }
            for(int j=0;j<bands;j++) for(int i=0;i<sides;i++)
            {
                if(j<bands-1) Tri(Point(i,j),Point(i,j+1),Point(i+1,j+1),color);
                if(j>0) Tri(Point(i+1,j+1),Point(i+1,j),Point(i,j),color);
            }
        }
        public Mesh Bake(string name)
        {
            Mesh mesh=new(){name=name,indexFormat=points.Count>65534?IndexFormat.UInt32:IndexFormat.UInt16};
            mesh.SetVertices(points); mesh.SetColors(colors); mesh.SetTriangles(indices,0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return mesh;
        }
        public GameObject Build(string name,Transform parent=null,Material material=null)
        {
            var go=new GameObject(name);
            go.transform.SetParent(parent,false);
            go.AddComponent<MeshFilter>().sharedMesh=Bake(name);
            go.AddComponent<MeshRenderer>().sharedMaterial=material?material:Paint;
            return go;
        }
    }
}