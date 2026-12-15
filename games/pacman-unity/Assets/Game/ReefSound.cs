using System.Collections.Generic;
using UnityEngine;

public class ReefSound
{
    readonly AudioSource source;
    readonly Dictionary<string,AudioClip> sounds = new Dictionary<string,AudioClip>();

    public ReefSound(GameObject g)
    {
        source=g.AddComponent<AudioSource>();
        void Note(string name,int hz,int end,float duration)
        {
            const int rate=44100;
            var data=new float[(int)(duration*rate)];
            float phase=0;
            for(int i=0;i<data.Length;i++)
            {
                float t=i/(float)data.Length;
                phase+=Mathf.Lerp(hz,end,Mathf.Min(t*3,1))*2*Mathf.PI/rate;
                data[i]=(Mathf.Sin(phase)+.18f*Mathf.Sin(phase*2.005f))*Mathf.Min(i/220f,1)*Mathf.Pow(1-t,2)*.28f;
            }
            var clip=AudioClip.Create(name,data.Length,1,rate,false);
            clip.SetData(data,0);
            sounds[name]=clip;
        }
        Note("pearl",660,880,.14f);
        Note("star",523,1568,.72f);
        Note("sonar",1050,1047,1.55f);
        Note("collision",294,82,.68f);
        Note("disarmed",320,1318,.42f);
        Note("reef_clear",392,1046,1.3f);
        Note("start",262,524,.38f);
        Note("pause",440,349,.31f);
        // Low, slowly beating underwater harmony. Integer cycles keep the loop seamless.
        var bed=new float[44100*8];
        for(int i=0;i<bed.Length;i++)
        {
            float p=i*2*Mathf.PI/bed.Length;
            bed[i]=.026f*(Mathf.Sin(880*p)+Mathf.Sin(881*p)+.52f*Mathf.Sin(1320*p)+.27f*Mathf.Sin(1584*p));
        }
        source.clip=AudioClip.Create("Lagoon",bed.Length,1,44100,false);
        source.clip.SetData(bed,0);
        source.loop=true;
        source.Play();
    }
    public void Play(string cue) => source.PlayOneShot(sounds[cue]);
    public bool Muted {get => source.mute; set => source.mute=value;}
}
