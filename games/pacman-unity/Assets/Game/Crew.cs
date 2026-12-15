using UnityEngine;

public sealed class Crew
{
    readonly ReefArt art;
    readonly Transform[] bodies = new Transform[4], shadows = new Transform[4], rings = new Transform[4];
    readonly Transform screw, shield, pulse;
    readonly Transform[] fins = new Transform[2], claws = new Transform[2], tentacles = new Transform[8];
    readonly Transform[] wake = new Transform[13];
    readonly Transform[] plankton = new Transform[62];
    readonly Transform[] sparks = new Transform[24];
    readonly Vector3[] velocity = new Vector3[24];
    int spark;
    readonly Transform[] pickups = new Transform[Dive.W*Dive.H];
    readonly Transform[] stars = new Transform[4];
    readonly Camera camera;
    Transform rocks;
    int map = -1, bubble;
    float nextBubble, zoom;
    Vector3 focus;

    Transform Body(Transform p, string color, float x,float y,float z, float a,float b,float c)
        => art.Orb(p,color,new Vector3(x,y,z),a,b,c);

    public Crew(Camera cam)
    {
        camera=cam;
        art = new ReefArt();
        var scene=ReefArt.Group("Pearl Drift");
        art.Ocean(scene);
        art.Garden(ReefArt.Group("Coral gardens",scene));
        for(int i=0;i<4;i++)
        {
            bodies[i]=ReefArt.Group(new[]{"Wren","Inky","Manta","Claw"}[i],scene);
            shadows[i]=art.Halo(scene,new Color(.002f,.015f,.07f,.84f),0,1.56f);
            rings[i]=art.Halo(scene,new Color(.45f,1,1,.9f),18,1.55f);
        }
        shield=art.Halo(scene,new Color(1,.85f,.1f,.95f),14,1.86f);
        pulse=art.Halo(scene,new Color(.1f,1,1,.85f),34,1);
        var hull=bodies[0];
        Body(hull,"FFB004",0,0,0,1.14f,.77f,.73f);
        Body(hull,"F97813",-.46f,0,0,.42f,.42f,.48f);
        Body(hull,"FFCC1B",-.055f,.33f,.01f,.4f,.27f,.36f);
        Body(hull,"F99925",-.13f,.49f,.05f,.105f,.35f,.11f);
        Body(hull,"FFB407",-.055f,.63f,.05f,.24f,.104f,.12f);
        Body(hull,"+FFEF99",.075f,.634f,.05f,.07f,.114f,.12f);
        Body(hull,"FFC520",-.44f,.065f,.03f,.18f,.76f,.18f).localRotation=Quaternion.Euler(0,0,23);
        Body(hull,"193450",.36f,.04f,0,.5f,.67f,.69f);
        Body(hull,"1CACE2",.415f,.066f,0,.5f,.588f,.607f);
        Body(hull,"0674AE",.443f,.022f,0,.49f,.53f,.568f);
        Body(hull,"+BBFFFF",.505f,.30f,-.095f,.14f,.075f,.24f);
        Body(hull,"+8BEDFF",.60f,.225f,-.108f,.054f,.088f,.108f);
        for (int i=0;i<12;i++)
        {
            float a=i*Mathf.PI/6;
            Body(hull,"FFD264",.302f,.04f+.335f*Mathf.Cos(a),.348f*Mathf.Sin(a),.05f,.05f,.05f);
        }
        foreach (int s in new[]{-1,1})
        {
            Body(hull,"FFF3BD",-.09f,.04f,s*.34f,.31f,.31f,.125f);
            Body(hull,"0B3959",-.09f,.04f,s*.385f,.235f,.235f,.07f);
            Body(hull,"+72E4FF",-.075f,.085f,s*.425f,.125f,.115f,.037f);
            Body(hull,"FF7A16",-.28f,-.13f,s*.39f,.41f,.12f,.4f);
            for(int i=0;i<3;i++)
                Body(hull,"BF5A15",-.25f-i*.065f,.063f,s*(.308f-i*.027f),.036f,.16f,.04f);
            Body(hull,"233F53",.264f,-.21f,s*.233f,.19f,.18f,.183f);
            Body(hull,"+FFEBA2",.313f,-.21f,s*.262f,.139f,.14f,.14f);
        }
        screw=ReefArt.Group("Propeller",hull);
        screw.localPosition=Vector3.left*.71f;
        Body(screw,"FFC05A",0,0,0,.105f,.67f,.12f);
        Body(screw,"FF7042",0,0,0,.12f,.12f,.64f);
        Body(screw,"173F56",0,0,0,.2f,.183f,.18f);
        var squid=bodies[1];
        Body(squid,"FA4179",0,.08f,0,.96f,.96f,.95f);
        Body(squid,"FF89A0",-.09f,.33f,.13f,.71f,.5f,.66f);
        for(int k=0;k<8;k++)
        {
            float a=k*Mathf.PI*.25f;
            tentacles[k]=Body(squid,"F64D78",Mathf.Cos(a)*.416f,-.23f,Mathf.Sin(a)*.416f,.44f,.30f,.26f);
            tentacles[k].localRotation=Quaternion.Euler(0,-45*k,0);
        }
        var ray=bodies[2];
        Body(ray,"3795FB",0,0,0,1.05f,.54f,.88f);
        Body(ray,"0A6EE6",0,-.07f,.55f,.093f,.14f,.93f);
        var crab=bodies[3];
        Body(crab,"FF6031",0,0,0,1.02f,.67f,.92f);
        for(int j=0;j<2;j++)
        {
            int s=j*2-1;
            fins[j]=Body(ray,"18C8FA",s*.48f,.01f,.05f,.87f,.165f,.62f);
            fins[j].localRotation=Quaternion.Euler(0,-24*s,0);
            for(int k=0;k<3;k++)
                Body(crab,"FA6635",s*.46f,-.125f,(k-1)*.205f,.48f,.14f,.143f)
                    .localRotation=Quaternion.Euler(0,-s*(k-1)*30,0);
            claws[j]=Body(crab,"FF7F32",s*.61f,.16f,-.16f,.37f,.29f,.48f);
            Body(crab,"FFBE44",s*.48f,.167f,-.38f,.15f,.14f,.26f);
            for(int n=1;n<=3;n++)
            {
                var t=bodies[n];
                float y=n==1 ? .28f : .223f;
                float z=n==2 ? -.264f : -.32f;
                Body(t,"FFFEFA",s*.177f,y,z,.312f,.33f,.3f);
                Body(t,"17213D",s*.167f,y+.087f,z-.098f,.163f,.183f,.153f);
                Body(t,"+FFFFFF",s*.167f-.03f,y+.15f,z-.126f,.047f,.064f,.05f);
            }
        }
        var pearls=ReefArt.Group("Pearls",scene);
        for(int i=0;i<pickups.Length;i++)
            pickups[i]=art.Orb(pearls,"+FFE9C6",ReefArt.At(i%Dive.W,i/Dive.W,.215f),.163f,.163f,.163f);
        for(int i=0;i<4;i++)
        {
            var star=stars[i]=ReefArt.Group("Sun star",pearls);
            star.position=ReefArt.At(i%2*20,i/2*10,.28f);
            Body(star,"FFAF09",0,0,0,.51f,.31f,.51f);
            for(int k=0;k<5;k++)
            {
                var a=Quaternion.Euler(0,k*72,0);
                art.Orb(star,"+FFAB09",a*Vector3.forward*.225f,.216f,.18f,.51f).localRotation=a;
                art.Orb(star,"+FFF4BF",a*Vector3.forward*.26f+Vector3.up*.1f,.068f,.05f,.068f);
            }
            art.Halo(star,new Color(1,.57f,0,.5f),0,1.9f).localPosition=Vector3.down*.16f;
        }
        for(int i=0;i<wake.Length;i++)
            wake[i]=art.Halo(scene,new Color(.59f,.96f,1,.88f),4,.001f);
        for(int i=0;i<plankton.Length;i++)
        {
            var p=art.Halo(scene,new Color(.4f,.98f,1,.51f),0,.075f+(i%8)*.014f);
            p.position=new Vector3(12*Mathf.Sin(i*33.3f),1,6*Mathf.Cos(i*63.8f));
            plankton[i]=p;
        }
        for(int i=0;i<sparks.Length;i++)
        {
            var particle=art.Orb(scene,"+FFCE5D",Vector3.zero,.001f,.001f,.001f);
            particle.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            sparks[i]=particle;
        }
    }

    public void Splash(Dive.Swimmer pilot,bool large)
    {
        int count=large ? 24 : 5;
        for(int i=0;i<count;i++)
        {
            int j=spark++%sparks.Length;
            float a=6.283f*i/count;
            sparks[j].position=ReefArt.At(pilot.x/60f,pilot.y/60f,.42f);
            sparks[j].localScale=Vector3.one*(large ? .15f : .083f);
            velocity[j]=new Vector3(Mathf.Cos(a),.9f+(i%3)*.52f,Mathf.Sin(a))*(large ? 2.2f : 1.16f);
        }
    }

    public void Draw(Dive g, float t, bool chase, bool moving)
    {
        if (map!=g.Reef)
        {
            if (rocks!=null)
            {
                foreach(var filter in rocks.GetComponentsInChildren<MeshFilter>()) Object.Destroy(filter.sharedMesh);
                Object.Destroy(rocks.gameObject);
            }
            rocks=art.Reef(g);
            map=g.Reef;
        }
        for(int i=0;i<pickups.Length;i++)
            if (pickups[i].gameObject.activeSelf!=(g.Cells[i]=='.')) pickups[i].gameObject.SetActive(g.Cells[i]=='.');
        for(int i=0;i<4;i++)
        {
            var h=i==0 ? g.Pilot : g.Hunters[i-1];
            var body=bodies[i];
            var pos=ReefArt.At(h.x/60f,h.y/60f,.02f);
            shadows[i].position=pos;
            float lift=h.stun>0 ? 1.29f+.09f*Mathf.Sin(t*8) : .55f;
            body.position=pos+Vector3.up*(lift+Mathf.Sin(t*4+i)*.049f);
            rings[i].gameObject.SetActive(h.stun>0 || (i==0 && g.Grace>0 && g.Lives<3));
            rings[i].position=pos+Vector3.up*.12f;
            body.localScale=Vector3.one*(h.stun>0 ? .48f : 1);
            if (i>0) body.rotation=Quaternion.Euler(0,-Dive.DX[h.dir]*25+Mathf.Sin(t*4+i)*5,0);
            else body.rotation=Quaternion.Lerp(body.rotation,Quaternion.Euler(0,Mathf.Max(0,h.dir-1)*90,0),1-Mathf.Exp(-24*Time.deltaTime));
            int idx=i%2*20+i/2*10*Dive.W;
            stars[i].gameObject.SetActive(g.Cells[idx]=='*');
            stars[i].rotation=Quaternion.Euler(0,t*30,0);
        }
        for(int i=0;i<8;i++)
            tentacles[i].localScale=new Vector3(.44f+.145f*Mathf.Sin(t*6+i),.28f,.25f);
        for(int i=0;i<2;i++)
        {
            int side=i==0 ? -1 : 1;
            fins[i].localRotation=Quaternion.Euler(0,-side*24,side*26*Mathf.Sin(t*5));
            claws[i].localRotation=Quaternion.Euler(0,side*(14+Mathf.Sin(t*6)*20),0);
        }
        screw.localRotation=Quaternion.Euler(t*(moving ? 1100 : 220),0,0);
        shield.gameObject.SetActive(g.Shield>0);
        shield.position=bodies[0].position;
        int elapsed=Dive.Cooldown-g.Pulse;
        if (elapsed==0 || (elapsed<5 && !pulse.gameObject.activeSelf)) pulse.position=shadows[0].position+Vector3.up*.53f;
        pulse.gameObject.SetActive(elapsed<37);
        pulse.localScale=Vector3.one*(.5f+elapsed*.29f);
        if (t>=nextBubble)
        {
            nextBubble=t+(moving ? .038f : .18f);
            var b=wake[bubble++%wake.Length];
            b.position=screw.position+new Vector3(0,0,.09f*Mathf.Sin(t*63));
            b.localScale=Vector3.one*(.10f+.12f*Mathf.Abs(Mathf.Sin(t*27)));
        }
        foreach(var b in wake)
        {
            b.rotation=camera.transform.rotation;
            b.position+=Vector3.up*Time.deltaTime*.55f;
            b.localScale*=Mathf.Exp(-1.95f*Time.deltaTime);
        }
        for(int j=0;j<plankton.Length;j++)
        {
            var p=plankton[j];
            p.rotation=camera.transform.rotation;
            p.position=new Vector3(12*Mathf.Sin(j*33.3f)+.27f*Mathf.Cos(t*.64f+j),
                .2f+Mathf.Repeat(j*.17f+t*.33f,2.7f),6*Mathf.Cos(j*63.8f));
        }
        for(int j=0;j<sparks.Length;j++)
        {
            var p=sparks[j];
            if (p.localScale.x<.001f) continue;
            p.position+=velocity[j]*Time.deltaTime;
            velocity[j].y-=Time.deltaTime*6;
            p.localScale*=Mathf.Exp(-4*Time.deltaTime);
        }
        zoom=Mathf.MoveTowards(zoom,chase?1:0,Time.deltaTime*2.3f);
        float f=Mathf.SmoothStep(0,1,zoom);
        focus=Vector3.Lerp(focus,shadows[0].position,1-Mathf.Exp(-9*Time.deltaTime));
        var rot=Quaternion.Euler(Mathf.Lerp(65,36,f),0,0);
        camera.orthographic=f==0;
        camera.orthographicSize=Mathf.Max(7.5f,11.95f/camera.aspect);
        camera.fieldOfView=Mathf.Lerp(11,49,f);
        float distance=f==0 ? 27 : Mathf.Lerp(camera.orthographicSize,3.3f,f)/Mathf.Tan(camera.fieldOfView*Mathf.Deg2Rad*.5f);
        camera.transform.SetPositionAndRotation(f*(focus+Vector3.up*.37f)-rot*Vector3.forward*distance,rot);
    }
}
