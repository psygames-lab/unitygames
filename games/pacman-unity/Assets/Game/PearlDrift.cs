using System;
using System.IO;
using PsyGamesLab.PsyUnity;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public sealed partial class PearlDrift : MonoBehaviour
{
    enum Mode { Port, Study, Connecting, Dive, Pause, Change, Closing, Finish, Replay }
    Mode mode;
    Dive game = new Dive();
    Crew crew;
    ReefSound sound;
    Camera cam;
    DepthOfField depth;
    PsySession session;
    bool capture, chase, ping, lost, won;
    bool mock, video, background;
    string endReason;
    float cueUntil;
    string subject = "pilot", saved, problem;
    int turn;
    float seconds, banner, rumble;
    string notice;
    Gamepad motor;
    int[][] replay;
    int cursor;
    bool replayPaused;
    static readonly int[] Empty = Array.Empty<int>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() => new GameObject("Pearl Drift").AddComponent<PearlDrift>();

    void Start()
    {
        Application.targetFrameRate=100;
        Time.fixedDeltaTime=1f/60;
        cam=Camera.main;
        cam.clearFlags=CameraClearFlags.SolidColor;
        cam.backgroundColor=ReefArt.Tint("04213A");
        var data=cam.GetUniversalAdditionalCameraData();
        data.renderPostProcessing=true;
        data.antialiasing=AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        var profile=FindAnyObjectByType<Volume>().profile;
        if (!profile.TryGet(out depth)) depth=profile.Add<DepthOfField>();
        depth.mode.Override(DepthOfFieldMode.Gaussian);
        depth.gaussianStart.Override(4.2f);
        depth.gaussianEnd.Override(8.5f);
        depth.gaussianMaxRadius.Override(1.3f);
        if (profile.TryGet(out Bloom bloom)) bloom.intensity.Override(.28f);
        if (profile.TryGet(out Vignette vignette)) vignette.intensity.Override(.21f);
        RenderSettings.ambientMode=AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=new Color(.86f,.94f,1);
        RenderSettings.ambientEquatorColor=new Color(.55f,.75f,.94f);
        RenderSettings.ambientGroundColor=new Color(.33f,.56f,.75f);
        var sun=FindAnyObjectByType<Light>();
        sun.transform.rotation=Quaternion.Euler(47,-33,0);
        sun.color=new Color(1,.94f,.84f);
        sun.intensity=1.8f;
        sun.shadowStrength=.66f;
        sun.shadows=LightShadows.Soft;
        crew=new Crew(cam);
        sound=new ReefSound(gameObject);
        SetupFonts();
#if REEF_SMOKE
        StartCoroutine(Smoke());
#endif
    }

    void Play()
    {
        WarmHud();
        game = new Dive { Event = Feedback };
        turn=0; ping=false; lost=won=false; problem=null; saved=null;
        banner=0;
        cueUntil=0;
        background=Application.runInBackground;
        if (capture)
        {
            try
            {
                string root=null;
#if REEF_SMOKE
                root=Environment.GetEnvironmentVariable("REEF_OUTPUT");
#endif
                session=new PsySession("pacman-unity",subject.Trim(),"pearl-drift",root,
                    initialState:game.State(),stepUsec:1000000.0/60,seed:0,
                    stateSchema:"pearl-drift/1",inputMap:"helm/1",
                    catalogId:"pearl-drift",catalogVersion:"1.0.0");
                if (mock || video)
                {
                    Application.runInBackground=true;
                    mode=Mode.Connecting;
                    string exe=Path.GetFullPath(Path.Combine(Application.dataPath,Application.isEditor ?
                        "../../../../psybridge/dist/PsyBridge/PsyBridge.exe" : "../PsyBridge/PsyBridge.exe"));
                    session.OpenBridge(mock,video,exe);
                    return;
                }
                BeginDive();
            }
            catch(Exception e) { RecordingError(e); return; }
        }
        else BeginDive();
    }

    void BeginDive()
    {
        session?.BeginBlock();
        session?.BeginEpisode();
        session?.Log("gameplay","round_start",new { reef=1, chase },10);
        mode=Mode.Dive;
        sound.Play("start");
    }

    void UpdateBridge()
    {
        var state=session.PollBridge();
        if (mode==Mode.Connecting && state==BridgeState.Ready)
        {
            cueUntil=Time.realtimeSinceStartup+.55f;
            BeginDive();
        }
        else if (mode==Mode.Closing && state==BridgeState.Closed) SaveResult(endReason);
    }

    void RecordingError(Exception e)
    {
        Debug.LogException(e);
        problem=e.Message switch {
            "bridge_missing"=>"请打开新版 PsyBridge Desktop 或检查游戏目录中的 PsyBridge",
            "window_missing"=>"请使用独立游戏窗口，保持可见且标题唯一",
            "obs_busy" or "busy"=>"OBS 或 PsyBridge 忙，请先结束其他输出并退出工作室模式",
            "obs_audio"=>"请在 OBS 中静音全局桌面音频和麦克风",
            "device_open_failed"=>"请检查 OBS WebSocket、游戏窗口和输出目录",
            _=>"采集中断   /   "+(e.Message.Length>48?e.Message.Substring(0,48):e.Message)
        };
        try { session?.Dispose(); } catch (Exception close) { Debug.LogException(close); }
        Application.runInBackground=background;
        session=null;
        mode=Mode.Finish;
    }

    void Finish(string why)
    {
        mode=Mode.Finish;
        won=why=="cleared";
        lost=why=="game_over";
        if (session==null) return;
        try
        {
            session.Log("gameplay","score",new { game.Score, game.Lives, game.Reef },41);
            if (session.BridgeState==BridgeState.Ready)
            {
                session.CloseBridge();
                endReason=why;
                mode=Mode.Closing;
                sound.Play("pause");
                return;
            }
            SaveResult(why);
        }
        catch(Exception e) { RecordingError(e); }
    }

    void SaveResult(string why)
    {
        session.End(why);
        if (session.Tick>0) saved=session.DirectoryPath;
        session=null;
        Application.runInBackground=background;
        mode=Mode.Finish;
    }

    void Feedback(string tag,int value)
    {
        sound.Play(tag);
        if (tag!="sonar") crew.Splash(game.Pilot,tag!="pearl");
        session?.Log("gameplay",tag,new { value, tick=session.Tick+1, score=game.Score,
            lives=game.Lives, col=game.Pilot.Col, row=game.Pilot.Row }, tag switch {
                "star"=>20, "disarmed"=>21, "collision"=>22, "sonar"=>23, "reef_clear"=>40, _=>0
            });
        if (tag=="pearl") return;
        if (tag=="star") Flash("STAR SHIELD   /   DOUBLE PEARLS");
        if (tag=="sonar") Flash(value==0 ? "SONAR   /   CLEAR" : "SONAR   /   STUN  x"+value);
        if (tag=="collision") Flash("HULL HIT   /   STEER TO DIVE");
        if (tag=="disarmed") Flash("DEFLECTED   +200");
        if (Gamepad.current!=null)
        {
            StopMotor();
            motor=Gamepad.current;
            motor.SetMotorSpeeds(tag=="collision" ? .62f : .15f,.28f);
            rumble=.17f;
        }
    }

    void StopMotor()
    {
        if (motor!=null && motor.added) motor.ResetHaptics();
        motor=null;
    }

    void Flash(string label) { banner=1.32f; notice=label; }

    void Pause()
    {
        mode=mode==Mode.Pause ? Mode.Dive : Mode.Pause;
        turn=0; ping=false;
        StopMotor();
        sound.Play("pause");
        try { session?.Log("gameplay",mode==Mode.Pause ? "pause" : "resume",markerCode:mode==Mode.Pause ? 11 : 12); }
        catch (Exception e) { RecordingError(e); }
    }

    void OnApplicationFocus(bool focus)
    {
#if !REEF_SMOKE
        if (!focus && mode==Mode.Dive) Pause();
#endif
    }
    void OnDisable()
    {
        StopMotor();
        if (session!=null)
        {
            session.Dispose();
            session=null;
            Application.runInBackground=background;
        }
    }

    void Return()
    {
        if (mode==Mode.Pause || mode==Mode.Change) Finish("stopped");
        else if (mode==Mode.Replay) mode=Mode.Finish;
        else if (mode==Mode.Port) Application.Quit();
        else { game=new Dive(); mode=Mode.Port; }
    }

    void Update()
    {
        if (motor!=null && (rumble-=Time.unscaledDeltaTime)<=0) StopMotor();
        var k=Keyboard.current;
        var pad=Gamepad.current;
        bool confirm=k?.enterKey.wasPressedThisFrame==true || pad?.buttonSouth.wasPressedThisFrame==true;
        bool back=k?.escapeKey.wasPressedThisFrame==true || pad?.buttonEast.wasPressedThisFrame==true;
        bool space=k?.spaceKey.wasPressedThisFrame==true || pad?.startButton.wasPressedThisFrame==true;
        if (session!=null && session.BridgeState!=BridgeState.Off)
        {
            bool waiting=mode==Mode.Connecting || mode==Mode.Closing;
            try
            {
                if (mode==Mode.Connecting && back)
                {
                    session.Dispose();
                    session=null;
                    Application.runInBackground=background;
                    mode=Mode.Port;
                    return;
                }
                UpdateBridge();
            }
            catch (Exception e) { RecordingError(e); return; }
            if (waiting) return;
        }
        if (mode==Mode.Study)
        {
            if (back || confirm) { if (string.IsNullOrWhiteSpace(subject)) subject="pilot"; mode=Mode.Port; }
            return;
        }
        if (k?.mKey.wasPressedThisFrame==true) sound.Muted=!sound.Muted;
        if (mode==Mode.Port)
        {
            if (k?.f1Key.wasPressedThisFrame==true) { mode=Mode.Study; return; }
            if (back) { Return(); return; }
            if (confirm || space) Play();
            return;
        }
        if (mode==Mode.Finish)
        {
            if (back) Return();
            else if (confirm) Play();
            else if (saved!=null && k?.rKey.wasPressedThisFrame==true) Replay();
            return;
        }
        if (mode==Mode.Replay)
        {
            if (back) Return();
            if (space || confirm) replayPaused=!replayPaused;
            if (k?.leftArrowKey.wasPressedThisFrame==true) Seek(-60);
            if (k?.rightArrowKey.wasPressedThisFrame==true) Seek(60);
            return;
        }
        if (k?.f2Key.wasPressedThisFrame==true) { Finish("stopped"); return; }
        if (mode==Mode.Change)
        {
            if (confirm || space) Continue();
            if (back) Return();
            return;
        }
        if (space || back || (mode==Mode.Pause && confirm)) { Pause(); return; }
        if (mode!=Mode.Dive) return;
        if (k?.cKey.wasPressedThisFrame==true || pad?.buttonNorth.wasPressedThisFrame==true) ToggleCamera();
        if (k?.eKey.wasPressedThisFrame==true || confirm) ping=true;
        int d=0;
        if (k!=null)
        {
            if (k.dKey.wasPressedThisFrame || k.rightArrowKey.wasPressedThisFrame) d=1;
            if (k.sKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame) d=2;
            if (k.aKey.wasPressedThisFrame || k.leftArrowKey.wasPressedThisFrame) d=3;
            if (k.wKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame) d=4;
        }
        if (pad!=null)
        {
            var v=pad.dpad.ReadValue()+pad.leftStick.ReadValue();
            int axis=v.sqrMagnitude<.32f ? 0 : Mathf.Abs(v.x)>Mathf.Abs(v.y) ? (v.x>0 ? 1:3) : (v.y>0 ? 4:2);
            if (axis!=0 && axis!=lastAxis) d=axis;
            lastAxis=axis;
        }
        if (d!=0) turn=d;
    }
    int lastAxis;

    void Continue()
    {
        game.Load(game.Reef+1);
        banner=0;
        turn=0; ping=false;
        try
        {
            session?.BeginEpisode();
            session?.Log("gameplay","round_start",new { reef=game.Reef+1, chase },10);
            mode=Mode.Dive;
        }
        catch (Exception e) { RecordingError(e); }
    }

    void ToggleCamera()
    {
        chase=!chase;
        try { session?.Log("gameplay","view",new { chase }); }
        catch (Exception e) { RecordingError(e); }
    }

    void FixedUpdate()
    {
        if (mode==Mode.Replay && !replayPaused)
        {
            if (cursor<replay.Length) Simulate();
            else replayPaused=true;
            return;
        }
        if (mode!=Mode.Dive) return;
        try
        {
            if (turn!=0) session?.Log("input","response",new { direction=turn, tick=session.Tick+1 });
            game.Step(turn,ping);
            if (session!=null)
            {
                int action=turn+(ping ? 8 : 0);
                session.RecordStep(action==0 ? Empty : new[]{ action },game.State());
            }
            turn=0; ping=false;
            if (game.Done) Finish(game.Lives==0 ? "game_over" : "cleared");
            else if (game.Next) { session?.EndEpisode(); mode=Mode.Change; }
        }
        catch(Exception e) { RecordingError(e); }
    }

    void LateUpdate()
    {
        bool menu=mode==Mode.Port || mode==Mode.Study;
        if (mode==Mode.Dive || menu || (mode==Mode.Replay && !replayPaused)) seconds+=Time.deltaTime;
        banner-=Time.deltaTime;
        crew.Draw(game,seconds,chase && !menu,mode==Mode.Dive && game.Pilot.dir!=0);
        depth.active=menu;
        if (menu)
        {
            cam.orthographic=false;
            cam.fieldOfView=39;
            var rot=Quaternion.Euler(24+3*Mathf.Sin(seconds*.51f),-14+6*Mathf.Sin(.37f*seconds),-6);
            cam.transform.SetPositionAndRotation(ReefArt.At(10,5,.5f)
                -rot*Vector3.right*(cam.aspect*.5f)-rot*Vector3.forward*3.62f,rot);
        }
    }

    void Replay()
    {
        try
        {
            var verification=new Dive();
            replay=PsyReplay.Verify<int>(saved,"pearl-drift/1","helm/1",verification.State(),1000000.0/60,0,actions=>{
                int action=actions.Length==0 ? 0 : actions[0];
                verification.Step(action&7,(action&8)!=0);
                return verification.State();
            });
            game=new Dive(); cursor=0; replayPaused=false;
            mode=Mode.Replay;
        }
        catch(Exception e) { problem="Replay: "+e.Message; }
    }

    void Simulate()
    {
        var actions=replay[cursor++];
        int action=actions.Length==0 ? 0 : actions[0];
        game.Step(action&7,(action&8)!=0);
    }
    void Seek(int delta)
    {
        int target=Mathf.Clamp(cursor+delta,0,replay.Length);
        if (target<cursor) { game=new Dive(); cursor=0; }
        while (cursor<target) Simulate();
        replayPaused=true;
    }
}
