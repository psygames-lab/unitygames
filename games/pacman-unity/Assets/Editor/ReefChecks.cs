using System;
using System.IO;
using PsyGamesLab.PsyUnity;
using UnityEngine;

public static class ReefChecks
{
    static void Check(bool ok,string message)
    {
        if (!ok) throw new InvalidOperationException(message);
    }

    public static void Verify()
    {
        string path=Path.GetFullPath("Build/Checks");
        using (var s=new PsySession("three-responses","test",root:path))
        {
            s.BeginBlock();
            s.BeginEpisode();
            s.BeginProbe();
            for(int i=1;i<=3;i++) s.Log("gameplay","response",new { number=i, hit=i!=2 });
            s.End();
            bool rejected=false;
            try { s.Log("gameplay","late"); } catch (InvalidOperationException) { rejected=true; }
            Check(rejected,"Closed session accepted an event");
            Debug.Log("THREE_OK "+s.DirectoryPath);
        }
        using (var interrupted=new PsySession("abort","test",root:path))
        {
            interrupted.BeginBlock();
            Debug.Log("ABORT_CHECK "+interrupted.DirectoryPath);
        }
        using (var editor=new PsySession("editor","test",root:path))
        {
            bool refused=false;
            try { editor.OpenBridge(false,true); }
            catch (InvalidOperationException e) { refused=e.Message=="window_missing"; }
            Check(refused && editor.BridgeState==BridgeState.Interrupted,"Editor capture must be refused");
            editor.End();
            Debug.Log("EDITOR_REFUSED "+editor.DirectoryPath);
        }

        var g=new Dive();
        for (int life=3;life>0;life--)
        {
            g.Grace=0;
            g.Hunters[0]=new Dive.Swimmer(10,5);
            g.Step(1,false);
            Check(g.Lives==life-1,"Collision ignored");
        }
        Check(g.Done,"Expected hull loss");
        g=new Dive();
        g.Step(1,true);
        Check(g.Pulse==480 && g.Hunters[2].stun>0,"Sonar range");
        g.Step(3,true);
        Check(g.Pulse==479 && g.Pilot.Centered,"Reversal or sonar cooldown");

        // A full two-reef traversal. Each letter holds for one tile. ! fires a pulse.
        string[] paths={
            "UURRULUULLLLLLLLLLLDDDDDDDRRDRRDRRDLLLLLLUUUUURURDRRUUULLLRRRUDDDRRUURRDRUUURRR!RRRRRRRRDDDDLDLLLDDDRRURRUULULDLLULLUULRDDDDDRLLLDDDLLLLULDRU!RRRRRRRRDRRRRUUDDLLLLLLLLUUULUURRLLLLLLLDDRRDURURLDLLRRLRUD!LLLLLUDRRUUUUURRRUURRRLLLLLLRLLLDULLLRLLDU!RRRRRRRRRRRRRRRRDDRRRLLLD",
            "DLLDDLLUUUULUURRRRUULLL!LLLLLLDDDDDRRURUULLRRUDDDRRRDRRURRRRUULLRUURRRRRRRRRDDDDDDDDLLLLDDLLLLUUUULRURRDRRRDURUR!LULUURRLLUDDDLLLDDDDRRDDRRRRUULLLLLLLLLLDRLLUDLDLLLLLLLLUURRRRDURLLUULRRRRURRUUUUDRRLLRLLRR!RRRUDRRRDULLRRDUDDRRRDDLDDLLLLLLLLLLRUDLLLLLLLLUU"
        };
        g=new Dive();
        const double dt=1000000.0/60;
        using (var log=new PsySession("pacman-unity","test","pearl-drift",path,g.State(),dt,0,"pearl-drift/1","helm/1"))
        {
            log.BeginBlock();
            foreach(string route in paths)
            {
                if (g.Next) g.Load(1);
                log.BeginEpisode();
                bool ping=false;
                foreach(char key in route)
                {
                    if(key=='!') {ping=true;continue;}
                    int d=" RDLU".IndexOf(key);
                    for(int i=0;i<12;i++)
                    {
                        int dir=i==0?d:0;
                        g.Step(dir,ping);
                        log.RecordStep(dir==0?Array.Empty<int>():new[]{dir+(ping?8:0)},g.State());
                        ping=false;
                    }
                }
                Check(g.Left==0,"Unreached pearls");
                log.EndEpisode();
            }
            log.End("cleared");
            Check(g.Done && g.Score==6310 && g.Lives==3,"Traversal outcome changed");
            var sim=new Dive();
            var steps=PsyReplay.Verify<int>(log.DirectoryPath,"pearl-drift/1","helm/1",sim.State(),dt,0,a=>{
                int v=a.Length==0?0:a[0];
                sim.Step(v&7,(v&8)!=0);
                return sim.State();
            });
            Check(steps.Length==log.Tick && g.Score==sim.Score,"Simulation mismatch");
            bool mismatch=false;
            try
            {
                PsyReplay.Verify<int>(log.DirectoryPath,"pearl-drift/1","helm/1",new Dive().State(),dt,0,a=>new {bad=true});
            }
            catch(InvalidDataException ex) { mismatch=ex.Message.Contains("tick 1"); }
            Check(mismatch,"Incorrect replay accepted");
            Debug.Log("CLEAR_OK "+g.Score+" "+steps.Length+" "+log.DirectoryPath);
        }
    }
}
