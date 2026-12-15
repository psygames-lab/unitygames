using System.IO;
using UnityEngine;

public sealed partial class PearlDrift
{
    Font heavy, text;
    GUIStyle style;
    Texture2D fade;
    const string Ice="EAFBFF", Mint="60F7D6", Gold="FFD464", Dim="A0CDDD", Navy="04182D";
    void SetupFonts()
    {
        heavy=Font.CreateDynamicFontFromOSFont(new[]{"Arial Black","Segoe UI Black","Arial"},48);
        text=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei UI","Microsoft YaHei","Segoe UI","Arial"},24);
        WarmHud();
        fade=new Texture2D(128,1);
        for(int x=0;x<128;x++) fade.SetPixel(x,0,new Color(.008f,.057f,.125f,1f-Mathf.SmoothStep(.005f,1,(x-32)/90f)));
        fade.Apply();
        fade.wrapMode=TextureWrapMode.Clamp;
    }

    void WarmHud()
    {
        // Populate both live atlases together so a new timer glyph cannot evict the score mid-frame.
        foreach(int size in new[]{15,16,17,18,24,25,28})
            heavy.RequestCharactersInTexture("ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789 /:.+sx",size,FontStyle.Bold);
        text.RequestCharactersInTexture("WASD C F2 转向全景跟随空格暂停结束",17);
        text.RequestCharactersInTexture("按方向键或 WASD 启航",18);
    }

    void Panel(float x,float y,float w,float h,string tint,float opacity=1)
    {
        Color c=ReefArt.Tint(tint); c.a=opacity;
        GUI.color=c;
        GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);
        GUI.color=Color.white;
    }

    void Label(string s,float x,float y,int size,string tint,bool big=false,float width=0)
    {
        style.font=big?heavy:text;
        style.fontStyle=size>=90?FontStyle.BoldAndItalic:big?FontStyle.Bold:FontStyle.Normal;
        style.fontSize=size;
        style.normal.textColor=ReefArt.Tint(tint);
        style.alignment=width>0 ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
        GUI.Label(new Rect(x,y-size*.84f,width>0?width:1250,size*1.68f),s,style);
    }

    bool Button(string label,float x,float y,float width,bool filled=false)
    {
        var rect=new Rect(x,y,width,52);
        bool hot=rect.Contains(Event.current.mousePosition);
        Panel(x,y+4,width,52,filled ? "BA7621" : "092C44");
        Panel(x,y,width,52,hot ? Mint : filled ? Gold : "14415B");
        Label(label,x,y+25,18,hot||filled?Navy:Ice,true,width);
        return GUI.Button(rect,GUIContent.none,GUIStyle.none);
    }

    void OnGUI()
    {
        if (style==null) style=new GUIStyle(GUIStyle.none);
        float scale=Mathf.Min(Screen.width/1440f,Screen.height/810f);
        float w=Screen.width/scale, h=Screen.height/scale;
        GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        float center=w*.5f;
        if (mode==Mode.Port || mode==Mode.Study)
        {
            GUI.DrawTexture(new Rect(0,0,w*.73f,h),fade);
            float x=w*.063f, y=h*.5f-302;
            Label("PSYGAMES LAB    /    ARCADE     01",x,y,16,Mint,true);
            Panel(x,y+28,58,4,Mint);
            if (mode==Mode.Port)
            {
                Label("PEARL",x-6,y+133,110,"11638C",true);
                Label("DRIFT",x-6,y+229,110,"BA6429",true);
                Label("PEARL",x-6,y+125,110,Ice,true);
                Label("DRIFT",x-6,y+221,110,Gold,true);
                Label("深海拾光    /    珊瑚礁追逐",x,y+305,24,Ice);
                Label("收集全部珍珠。用声呐定住追兵，海星护盾可反击。",x,y+352,18,Dim);
                if (Button("PLAY     /     ENTER",x,y+418,305,true)) Play();
                if (Button("F1    STUDY",x+318,y+418,165)) mode=Mode.Study;
                Label(capture ? "本地记录"+(mock?"  +  Mock":"")+(video?"  +  OBS 录像":"")+"   /   "+subject :
                    "自由游玩   /   不记录行为数据",x,y+505,17,capture?Gold:Dim);
                Label("WASD   转向      E   声呐      C   镜头      空格   暂停",x,y+580,17,Ice);
                Label("M   音效      ESC   退出      支持手柄",x,y+615,16,Dim);
            }
            else
            {
                Label("STUDY",x,y+86,53,Ice,true);
                Label("征得同意后开启。操作、状态和得分保存在本机。",x,y+152,18,Ice);
                Label("参与者代号   /   请勿填写真实姓名",x,y+207,17,Mint);
                var field=new GUIStyle(GUI.skin.textField) {font=text,fontSize=22,alignment=TextAnchor.MiddleLeft};
                subject=GUI.TextField(new Rect(x,y+232,394,46),subject,24,field);
                if (Button(capture?"RECORD   ON":"RECORD   OFF",x,y+304,222,capture))
                {
                    capture=!capture;
                    if (!capture) mock=video=false;
                }
                if (Button("FOLDER",x+238,y+304,156)) ShowFolder();
                if (capture)
                {
                    Label("PSYBRIDGE    /    可选模拟标记与游戏窗口录像",x,y+402,17,Mint);
                    if (Button(mock?"MOCK   ON":"MOCK   OFF",x,y+426,190,mock)) mock=!mock;
                    if (Button(video?"OBS   ON":"OBS   OFF",x+204,y+426,190,video)) video=!video;
                    Label(video?"将录制游戏画面和应用声音。请保持窗口可见。":"Mock 仅模拟打标。OBS 关闭时不会录像。",x,y+515,17,video?Gold:Dim);
                }
                if (Button("DONE",x,y+561,198,true))
                {
                    if(string.IsNullOrWhiteSpace(subject)) subject="pilot";
                    mode=Mode.Port;
                }
            }
            return;
        }

        Panel(0,0,w,69,Navy,.96f);
        Panel(0,68,w,2,"36AEB8");
        Label("PEARL",34,34,24,Ice,true);
        Label("DRIFT",131,34,24,Gold,true);
        Label("REEF    0"+(game.Reef+1),282,34,17,Mint,true);
        Label("SCORE",center-207,34,15,Dim,true);
        Label(game.Score.ToString("D6"),center-129,33,28,Ice,true);
        Label("LEFT",center+51,34,15,Dim,true);
        Label(game.Left.ToString("D3"),center+114,33,25,Ice,true);
        if (session!=null && mode!=Mode.Connecting) Label(video?"OBS REC":mock?"MOCK":"REC",w-387,34,16,"FF827A",true);
        Label("HULL",w-263,34,15,Dim,true);
        for(int j=0;j<3;j++)
        {
            Panel(w-198+53*j,25,45,18,j<game.Lives ? Gold : "21445A");
            if(j<game.Lives) Panel(w-198+53*j,25,45,4,"FFF1B9");
        }
        if (mode==Mode.Connecting || mode==Mode.Closing)
        {
            bool opening=mode==Mode.Connecting;
            Panel(0,0,w,h,Navy,.76f);
            Label(opening?"CONNECTING":"SAVING",center-320,h*.47f,42,Ice,true,640);
            Label(opening?"等待 PsyBridge 就绪    /    ESC 取消":"正在核对回执并保存文件，请稍候",
                center-320,h*.55f,19,Mint,false,640);
            if (!opening) Panel(28,90,82,82,"FFFFFF");
            return;
        }
        if (session!=null && Time.realtimeSinceStartup<cueUntil) Panel(28,90,82,82,"FFFFFF");
        Panel(0,h-64,w,64,Navy,.96f);
        if (mode==Mode.Replay)
        {
            Label("REPLAY   /   VERIFIED",28,h-34,18,Mint,true);
            Label($"{cursor/60f:F1} s    /    {replay.Length/60f:F1} s",310,h-34,18,Ice);
            Panel(510,h-35,w-1020,6,"24516A");
            Panel(510,h-35,(w-1020)*cursor/replay.Length,6,Mint);
            Label("空格  "+(replayPaused?"播放":"暂停")+"      左右  跳转 1 秒      ESC  返回",w-455,h-34,18,Ice);
            return;
        }
        Label("E   SONAR",34,h-33,18,Mint,true);
        Panel(163,h-37,135,9,"16415A");
        Panel(163,h-37,135*(1-game.Pulse/(float)Dive.Cooldown),9,Mint);
        Label(game.Pulse==0 ? "READY" : $"{game.Pulse/60f:F1}s",313,h-33,16,Ice,true);
        Label("WASD  转向     C  "+(chase?"全景":"跟随")+"     空格  暂停     F2  结束",w-470,h-33,17,Dim);
        if (mode==Mode.Dive)
        {
            string hint=banner>0 ? notice : game.Shield>0 ? $"SHIELD    {game.Shield/60f:F1} s" :
                game.Pilot.dir==0 ? "按方向键或 WASD 启航" : "";
            Label(hint,center-300,h-33,18,Gold,banner>0||game.Shield>0,600);
            return;
        }
        Panel(0,0,w,h,Navy,.55f);
        float top=(h-350)/2;
        Panel(center-332,top,664,350,Navy,.98f);
        Panel(center-332,top,664,5,Mint);
        bool finish=mode==Mode.Finish;
        string title=mode==Mode.Pause?"PAUSED":mode==Mode.Change?"REEF CLEAR":won?"DIVE COMPLETE":lost?"HULL LOST":"DIVE ENDED";
        Label(title,center-325,top+73,43,Ice,true,650);
        Label($"SCORE   {game.Score:D6}       /       REEF   0{game.Reef+1}",center-320,top+139,22,Gold,true,640);
        if (problem!=null) Label(problem,center-310,top+186,16,"FF827A",false,620);
        else if (finish) Label(saved==null?"本局未保存":(video?"录像已归档   /   ":"")+"记录已保存   /   R 核验并回放",center-300,top+187,17,Dim,false,600);
        else Label(mode==Mode.Pause?"M   "+(sound.Muted?"打开声音":"静音")+"       F2   结束本局":"按回车键前往下一片珊瑚礁",center-300,top+187,18,Dim,false,600);
        if (Button(finish?"PLAY AGAIN":mode==Mode.Pause?"RESUME":"NEXT REEF",center-271,top+241,217,true))
        {
            if (finish) Play(); else if (mode==Mode.Pause) Pause(); else Continue();
        }
        if (Button(finish?"HOME":"END",center-40,top+241,148)) Return();
        if (saved!=null && finish && Button("FOLDER",center+122,top+241,148)) ShowFolder();
    }

    void ShowFolder()
    {
        string dir=saved ?? Path.Combine(Application.persistentDataPath,"Sessions");
        Directory.CreateDirectory(dir);
        Application.OpenURL(new System.Uri(dir).AbsoluteUri);
    }
}
