using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Rendering;
using System;
using Object=UnityEngine.Object;

namespace SunEscape
{
 public static class Art
 {
    public static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
    public static Color Ink(string hex) { ColorUtility.TryParseHtmlString(hex[0]=='#'?hex:"#"+hex,out var color);return color; }
    static Dictionary<string,Material> paints=new Dictionary<string,Material>();
    static Dictionary<int,Mesh> shapes=new Dictionary<int,Mesh>();
    static Font font;
    static Material signMat;
    public static Font Font => font?font:(font=Resources.Load<Font>("SunFont"));
    public static Material Paint(string hex)
    {
        if(paints.TryGetValue(hex,out var m) && m)return m;
        m=new Material(Resources.Load<Material>("Palette")){name=hex};
        m.SetColor("_BaseColor",Ink(hex));m.SetFloat("_Smoothness",.12f);
        paints[hex]=m;return m;
    }
    public static Transform Group(Transform parent,string name,Vector3 pos,float yaw=0)
    {
        var t=new GameObject(name).transform;
        t.SetParent(parent,false); t.localPosition=pos;t.localRotation=Quaternion.Euler(0,yaw,0);
        return t;
    }
    static Mesh Unit(int id)
    {
        if(shapes.TryGetValue(id,out var m) && m)return m;
        if(id==0){
            var ob=GameObject.CreatePrimitive(PrimitiveType.Cube);ob.SetActive(false);
            m=ob.GetComponent<MeshFilter>().sharedMesh; Object.Destroy(ob);shapes[id]=m;return m;
        }
        var p=new List<Vector3>();
        void Tri(Vector3 a,Vector3 b,Vector3 c){
            if (Vector3.Cross(b-a,c-a).sqrMagnitude<1e-10f)return;
            if(Vector3.Dot(a+b+c,Vector3.Cross(b-a,c-a))<0){var k=b;b=c;c=k;}
            p.Add(a);p.Add(b);p.Add(c);
        }
        int n=id==1?10:id;
        Vector3 Ring(int i,int j){
            float a=2*Mathf.PI*i/n,b=Mathf.PI*(j/6f-.5f);
            return new Vector3(Mathf.Cos(a)*Mathf.Cos(b),Mathf.Sin(b),Mathf.Sin(a)*Mathf.Cos(b))*.5f;
        }
        for(int i=0;i<n;i++){
            if(id==1){
                for(int y=0;y<6;y++){
                    var a=Ring(i,y);var b=Ring(i+1,y); var c=Ring(i+1,y+1);var d=Ring(i,y+1);
                    Tri(a,b,c);Tri(c,d,a);
                }
            }else{
                var u=Vector3.up*.5f;var a=Ring(i,3);var b=Ring(i+1,3);
                Tri(u,a+u,b+u);Tri(-u,b-u,a-u);Tri(a+u,a-u,b+u);Tri(b+u,b-u,a-u);
            }
        }
        m=new Mesh {name="Unit "+id};m.SetVertices(p);int[] ii=new int[p.Count]; for(int i=0;i<ii.Length;i++)ii[i]=i;
        m.triangles=ii;m.RecalculateNormals();m.RecalculateBounds();shapes[id]=m;return m;
    }
    static Transform Part(Transform parent,Vector3 pos,Vector3 size,string hex,int shape,float yaw=0)
    {
        var g=Group(parent,"Part",pos,yaw);g.localScale=size;
        g.gameObject.AddComponent<MeshFilter>().sharedMesh=Unit(shape);
        g.gameObject.AddComponent<MeshRenderer>().sharedMaterial=Paint(hex);return g;
    }
    public static Transform Box(Transform parent,Vector3 position,Vector3 size,string hex,bool solid=false,float yaw=0){
        var t=Part(parent,position,size,hex,0,yaw);if(solid)Solid(t,Vector3.zero,Vector3.one);return t;
    }
    public static Transform Ball(Transform parent,Vector3 position,Vector3 size,string hex)=>Part(parent,position,size,hex,1);
    public static Transform Cyl(Transform parent,Vector3 position,float radius,float height,string hex,int sides=12)=>Part(parent,position,V(radius*2,height,radius*2),hex,Mathf.Max(3,sides));
    public static Transform Beam(Transform parent,Vector3 a,Vector3 b,float width,string hex){
        var t=Box(parent,(a+b)*.5f,V(width,(a-b).magnitude,width),hex);
        t.localRotation=Quaternion.FromToRotation(Vector3.up,b-a);return t;
    }
    public static BoxCollider Solid(Transform parent,Vector3 center,Vector3 size){
        var b=parent.gameObject.AddComponent<BoxCollider>();b.center=center;b.size=size;return b;
    }
    public static TextMesh Sign(Transform parent,string text,Vector3 pos,float height,string hex,float yaw=0)
    {
        var t=Group(parent,"Lettering",pos,yaw);
        var m=t.gameObject.AddComponent<TextMesh>();
        m.font=Font;m.fontSize=56;m.characterSize=height*10/56;m.lineSpacing=.84f;
        m.anchor=TextAnchor.MiddleCenter;m.alignment=TextAlignment.Center;m.color=Ink(hex);m.text=text;
        var r=t.GetComponent<MeshRenderer>();
        if(!signMat){
            signMat=new Material(Resources.Load<Shader>("Lettering"));
            signMat.mainTexture=Font.material.mainTexture;
            UnityEngine.Font.textureRebuilt+=RefreshFont;
        }
        r.sharedMaterial=signMat;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;return m;
    }
    static void RefreshFont(Font f){if(signMat && f==font)signMat.mainTexture=f.material.mainTexture;}
    public static void Batch(Transform root)
    {
        var map=new Dictionary<Vector2Int,List<CombineInstance>>();
        var colors=new Dictionary<Vector2Int,List<Vector2>>();
        var atlas=new Texture2D(32,32,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
        var lookup=new Dictionary<Material,Vector2>();
        var mat=new Material(Resources.Load<Material>("Palette"));
        mat.SetTexture("_BaseMap",atlas);mat.SetColor("_BaseColor",Color.white);mat.SetFloat("_Smoothness",.13f);
        Matrix4x4 local=root.worldToLocalMatrix;
        foreach(var m in root.GetComponentsInChildren<MeshFilter>()){
            if(m.sharedMesh==null)continue;
            var r=m.GetComponent<MeshRenderer>(); if(!r || !r.enabled)continue;
            var material=r.sharedMaterial;
            if(!lookup.TryGetValue(material,out var uv)){
                int n=lookup.Count;
                uv=new Vector2((n%32+.5f)/32,(n/32+.5f)/32);
                atlas.SetPixel(n%32,n/32,material.GetColor("_BaseColor"));lookup.Add(material,uv);
            }
            var p=m.transform.position;var key=new Vector2Int(Mathf.FloorToInt(p.x/10),Mathf.FloorToInt(p.z/10));
            if(!map.ContainsKey(key)){map[key]=new List<CombineInstance>();colors[key]=new List<Vector2>();}
            map[key].Add(new CombineInstance{mesh=m.sharedMesh,transform=local*m.transform.localToWorldMatrix});
            var uvs=colors[key];for(int i=0;i<m.sharedMesh.vertexCount;i++)uvs.Add(uv);
            r.enabled=false;
            if(m.transform.childCount==0 && !m.TryGetComponent<Collider>(out _))Object.Destroy(m.gameObject);
            else{Object.Destroy(r); Object.Destroy(m);}
        }
        atlas.Apply();
        foreach(var pair in map){
            var mesh=new Mesh{name="School Block "+pair.Key,indexFormat=IndexFormat.UInt32};
            mesh.CombineMeshes(pair.Value.ToArray(), true,true);mesh.SetUVs(0,colors[pair.Key]);mesh.RecalculateBounds();
            var cell=Group(root,mesh.name,Vector3.zero);cell.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            cell.gameObject.AddComponent<MeshRenderer>().sharedMaterial=mat;
        }
    }
 }
}
