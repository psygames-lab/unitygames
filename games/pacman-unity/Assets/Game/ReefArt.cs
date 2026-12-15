using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public sealed class ReefArt
{
    public static Vector3 At(float col, float row, float height = 0) => new Vector3(col-10, height, 5-row);
    public static Transform Group(string name, Transform parent = null)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent,false);
        return t;
    }

    readonly Dictionary<string, Material> colors = new Dictionary<string, Material>();
    readonly Dictionary<PrimitiveType, Mesh> meshes = new Dictionary<PrimitiveType, Mesh>();
    readonly Dictionary<Vector2, Mesh> walls = new Dictionary<Vector2, Mesh>();
    readonly Shader lit = Shader.Find("Universal Render Pipeline/Lit");
    readonly Shader foam = Resources.Load<Shader>("Foam");

    public static Color Tint(string hex) { ColorUtility.TryParseHtmlString("#"+hex,out var c); return c; }
    public Material Paint(string hex)
    {
        if (colors.TryGetValue(hex,out var m)) return m;
        var shader=hex=="19D4C3" || hex=="008BC6" ? Resources.Load<Shader>("Enamel") : lit;
        m = new Material(shader) { name = hex, enableInstancing = true };
        bool glow = hex.StartsWith("+");
        Color c = Tint(glow ? hex.Substring(1) : hex);
        m.SetColor("_BaseColor",c);
        if (shader==lit) m.SetFloat("_Smoothness",.68f);
        if (glow)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c.linear * 1.35f);
        }
        colors.Add(hex,m);
        return m;
    }

    Mesh Shape(PrimitiveType type)
    {
        if (meshes.TryGetValue(type,out var mesh)) return mesh;
        var g = GameObject.CreatePrimitive(type);
        mesh = g.GetComponent<MeshFilter>().sharedMesh;
        Object.Destroy(g);
        meshes.Add(type,mesh);
        return mesh;
    }

    Transform Part(Transform root, Mesh mesh, Material mat, Vector3 pos, Vector3 size)
    {
        var t = Group(mat.name,root);
        t.localPosition = pos;
        t.localScale = size;
        t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = mat;
        return t;
    }

    public Transform Orb(Transform root, string hex, Vector3 pos, float x, float y, float z)
        => Part(root,Shape(PrimitiveType.Sphere),Paint(hex),pos,new Vector3(x,y,z));

    public Transform Halo(Transform root, Color color, float ring, float size)
    {
        var mat = new Material(foam) {color=color};
        mat.SetFloat("_Ring",ring);
        var t = Part(root,Shape(PrimitiveType.Quad),mat,Vector3.zero,new Vector3(size,size,1));
        t.localRotation = Quaternion.Euler(90,0,0);
        t.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        return t;
    }

    public void Ocean(Transform root)
    {
        var sea = Part(root,Shape(PrimitiveType.Quad),new Material(Resources.Load<Shader>("Lagoon")),
            Vector3.zero,new Vector3(160,160,1));
        sea.localRotation = Quaternion.Euler(90,0,0);
        sea.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
    }

    // Rounded extrusions with a soft bevel along the upper edge.
    Mesh Slab(float w,float h)
    {
        var key = new Vector2(w,h);
        if (walls.TryGetValue(key,out var mesh)) return mesh;
        const int n = 32;
        float radius = Mathf.Min(.34f,Mathf.Min(w,h)*.48f);
        var v = new Vector3[n*4+1];
        var indices = new List<int>();
        for (int k=0;k<4;k++)
        for (int j=0;j<n;j++)
        {
            int corner = j/8;
            float angle = (corner+(j%8)/7f)*Mathf.PI*.5f;
            float r = radius - (k==3 ? .082f : k==2 ? .021f : 0);
            float x = (corner==1 || corner==2 ? -1 : 1)*(w*.5f-radius);
            float z = (corner>=2 ? -1 : 1)*(h*.5f-radius);
            int a=k*n+j, b=k*n+(j+1)%n;
            v[a]=new Vector3(x+Mathf.Cos(angle)*r,k==0 ? 0 : k==1 ? .68f : k==2 ? .90f : 1,z+Mathf.Sin(angle)*r);
            if (k<3) indices.AddRange(new[]{a,a+n,b,b,a+n,b+n});
            else indices.AddRange(new[]{4*n,b,a});
        }
        v[4*n]=Vector3.up;
        mesh=new Mesh {vertices=v,triangles=indices.ToArray()};
        mesh.RecalculateNormals();
        walls.Add(key,mesh);
        return mesh;
    }

    void Wall(Transform root, float x,float y,float dx,float dy,bool rail,int reef=0)
    {
        void Layer(float baseY,float height,float width,string hex)
        {
            Part(root,Slab(dx+width,dy+width),Paint(hex),At(x,y,baseY),new Vector3(1,height,1));
        }
        Layer(-.03f,.28f,.91f,"065171");
        Layer(.19f,.19f,.87f,rail ? "ED6D47" : "036481");
        Layer(.31f,.086f,.83f,rail ? "FFCE76" : "ACFFED");
        Layer(.36f,.108f,.74f,rail ? "114F6B" : reef==0 ? "19D4C3" : "008BC6");
    }

    public Transform Reef(Dive game)
    {
        var root=Group("Porcelain reef");
        for(int y=0;y<Dive.H;y++)
        for(int x=0;x<Dive.W;x++)
        {
            if (game.Open(x,y)) continue;
            int len=1;
            if (x==0 || game.Open(x-1,y))
            {
                while (x+len<Dive.W && !game.Open(x+len,y)) len++;
                if (len>1 || ((y==0 || game.Open(x,y-1)) && (y==Dive.H-1 || game.Open(x,y+1))))
                    Wall(root,x+(len-1)*.5f,y,len-1,0,false,game.Reef);
            }
            if (y==0 || game.Open(x,y-1))
            {
                len=1;
                while(y+len<Dive.H && !game.Open(x,y+len)) len++;
                if (len>1) Wall(root,x,y+(len-1)*.5f,0,len-1,false,game.Reef);
            }
        }
        foreach(int sign in new[]{-1,1})
        {
            Wall(root,10,5+sign*6,22,0,true);
            Wall(root,10+sign*11,5,0,12,true);
            for(int i=-44;i<=44;i++)
            {
                bool major=i%4==0;
                string trim=major?"FFBF5B":"3B97B0";
                Orb(root,trim,At(10+i*.25f,5+sign*6,.47f),major?.053f:.032f,.029f,major?.22f:.096f);
                if (i>-24 && i<24)
                    Orb(root,trim,At(10+sign*11,5+i*.25f,.47f),major?.22f:.096f,.029f,major?.053f:.032f);
            }
            for(int j=-1;j<=1;j+=2)
            {
                var at=At(10+sign*11,5+j*6,.47f);
                Orb(root,"FFBE53",at,.61f,.18f,.61f);
                Orb(root,"ED6D47",at+Vector3.up*.08f,.41f,.15f,.41f);
            }
        }
        Combine(root);
        return root;
    }

    // Batch fixed scenery by material, retaining separate moving parts.
    public void Combine(Transform root)
    {
        var groups=new Dictionary<Material,List<CombineInstance>>();
        foreach(var filter in root.GetComponentsInChildren<MeshFilter>())
        {
            var mat=filter.GetComponent<Renderer>().sharedMaterial;
            if (!groups.TryGetValue(mat,out var list)) groups[mat]=list=new List<CombineInstance>();
            list.Add(new CombineInstance { mesh=filter.sharedMesh, transform=root.worldToLocalMatrix * filter.transform.localToWorldMatrix });
            filter.gameObject.SetActive(false);
            Object.Destroy(filter.gameObject);
        }
        foreach(var pair in groups)
        {
            var mesh=new Mesh {indexFormat=IndexFormat.UInt32};
            mesh.CombineMeshes(pair.Value.ToArray());
            Part(root,mesh,pair.Key,Vector3.zero,Vector3.one);
        }
    }

    public void Garden(Transform root)
    {
        var rng=new System.Random(49);
        float Pick(float a,float b) => Mathf.Lerp(a,b,(float)rng.NextDouble());
        string[] colors={"FF4763","FF9359","A261E6","09CDB6","FFA085"};
        for(int side=-1;side<=1;side+=2)
        for(int i=0;i<21;i++)
        {
            float z=Pick(-7,7);
            var p=new Vector3(side*Pick(11.92f,14.1f),.05f,z);
            var c=colors[rng.Next(colors.Length)];
            Orb(root,"19628C",p,Pick(1,2),.85f,Pick(.8f,1.6f));
            for(int k=0;k<6;k++)
            {
                float q=Pick(-1,1);
                var branch=p+new Vector3(q*.5f,.22f,Pick(-.55f,.55f));
                float height=Pick(.38f,1.36f);
                var stem=Orb(root,c,branch+Vector3.up*height*.4f,.22f,height,.23f);
                stem.localRotation=Quaternion.Euler(Pick(-38,38),0,-q*47);
                Orb(root,k%2==0 ? c : "FFD09B",stem.localPosition+stem.up*height*.42f,.2f,.23f,.2f);
            }
            for(int k=0;k<4;k++)
            {
                var blade=Orb(root,k%2==0 ? "26BBA0" : "97D754",p+new Vector3(Pick(-.6f,.6f),.6f,Pick(-.5f,.5f)),.23f,Pick(.8f,2),.14f);
                blade.localRotation=Quaternion.Euler(Pick(-38,38),0,Pick(-60,60));
            }
        }
        Combine(root);
    }
}
