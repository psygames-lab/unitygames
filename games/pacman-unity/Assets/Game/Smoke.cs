#if REEF_SMOKE
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

public sealed partial class PearlDrift
{
    IEnumerator Smoke()
    {
        Application.runInBackground=true;
        InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        Time.captureFramerate=60;
        string path=Environment.GetEnvironmentVariable("REEF_OUTPUT");
        var device=InputSystem.AddDevice<Keyboard>();
        void Tap(Key key) => InputSystem.QueueStateEvent(device,new KeyboardState(key));
        void Release() => InputSystem.QueueStateEvent(device,new KeyboardState());
        void Shot(string name) => ScreenCapture.CaptureScreenshot(Path.Combine(path,name+".png"));
        if (Environment.GetEnvironmentVariable("REEF_FILM")=="1")
        {
            const string course="UURRULUULLLLLLLLLLLDDDDDDDRRDRRDRRDLLLLLLUUUUURURDRR";
            for(int i=-120;i<course.Length*12;i++)
            {
                if (i==-18) Tap(Key.Enter);
                else if (i==31 || i==175 || i==302 || i==501) Tap(Key.C);
                else if (i==143) Tap(Key.E);
                else if (i>=0 && i%12==0)
                    Tap(course[i/12] switch {'U'=>Key.W,'D'=>Key.S,'L'=>Key.A,_=>Key.D});
                else Release();
                if(i>=-96 && i%2==0) Shot("frame"+((i+96)/2).ToString("D4"));
                yield return null;
            }
            Debug.Log("PREVIEW_OK "+game.Score);
            Application.Quit();
            yield break;
        }
        for(int i=0;i<55;i++) yield return null;
        Shot("port");
        yield return null;
        Tap(Key.F1); yield return null; Release(); yield return null;
        if (mode!=Mode.Study) throw new Exception("Study menu");
        capture=true; subject="QA";
        string test=Environment.GetEnvironmentVariable("REEF_BRIDGE") ?? "";
        mock=test.Contains("mock");
        video=test.Contains("obs");
        Shot("study");
        yield return null;
        Tap(Key.Enter); yield return null; Release(); yield return null;
        Tap(Key.Enter); yield return null; Release(); yield return null;
        while (mode==Mode.Connecting) yield return null;
        if(mode!=Mode.Dive || session==null) throw new Exception("No session");
        float start=Time.realtimeSinceStartup;
        string dir=session.DirectoryPath;
        for (int f=0;f<248;f++)
        {
            switch(f)
            {
                case 0: Tap(Key.D); break;
                case 24: Shot("reef"); break;
                case 30: Tap(Key.S); break;
                case 54: Tap(Key.E); break;
                case 70: Shot("ping"); break;
                case 73: Tap(Key.C); break;
                case 86: Tap(Key.A); break;
                case 110: Shot("chase"); break;
                case 133: Tap(Key.Space); break;
                case 138:
                    if (mode!=Mode.Pause) throw new Exception("Pause");
                    Shot("pause");
                    if (test=="mock-abort")
                    {
                        File.WriteAllText(Path.Combine(path,"session.txt"),dir);
                        Application.Quit();
                        yield break;
                    }
                    if (mock || video)
                        while (Time.realtimeSinceStartup-start<5.4f && mode==Mode.Pause) yield return null;
                    break;
                case 147: Tap(Key.Space); break;
                case 170: Tap(Key.W); break;
                case 186: Tap(Key.C); break;
                case 222: Tap(Key.F2); break;
                case 225:
                    while (mode==Mode.Closing) yield return null;
                    if (saved!=dir || game.Score==0) throw new Exception("No score or export");
                    Shot("end"); break;
                case 227: Tap(Key.R); break;
                case 237:
                    if (mode!=Mode.Replay || cursor==0) throw new Exception("Replay: "+problem);
                    Shot("replay"); break;
                default: Release(); break;
            }
            yield return null;
        }
        File.WriteAllText(Path.Combine(path,"session.txt"),dir);
        Debug.Log("REEF_SMOKE_OK "+dir);
        Application.Quit();
    }
}
#endif
