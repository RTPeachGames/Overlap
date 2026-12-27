using Overlap.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DefaultExecutionOrder(100)]
public sealed partial class ArcadeCanvas
{
    private TetrisRoot board;
    private ArcadeSound sound;
    private int born, selection;
    private bool title, credits, leaving;
    private Vector2 mouse;
    private bool click, confirm;
    private static bool reduced;
    private static bool sized;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        SceneManager.sceneLoaded -= Install;
        SceneManager.sceneLoaded += Install;
    }

    private static void Install(Scene scene,LoadSceneMode mode)
    {
        bool end=scene.name=="End screen";
        if (!end && scene.name!="Opening Screen" && scene.name!="Tutorial" && scene.name!="Game") return;
        // The serialized opening delay, skip and raw-key audio graphs are superseded.
        TetrisRoot root=null;
        AudioSource soundtrack=null;
        foreach (var obj in scene.GetRootGameObjects())
        {
            if (!end)
                foreach (var m in obj.GetComponentsInChildren<Unity.VisualScripting.ScriptMachine>(true)) m.enabled=false;
            foreach (var source in obj.GetComponentsInChildren<AudioSource>(true))
            {
                source.Stop();
                if (source.loop && source.clip) soundtrack=source;
            }
            if (!root) root=obj.GetComponentInChildren<TetrisRoot>();
        }
        var layer=new GameObject("Arcade",typeof(RectTransform),typeof(Canvas));
        SceneManager.MoveGameObjectToScene(layer,scene);
        var canvas=layer.GetComponent<Canvas>();
        canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder=32000;
        var view=layer.AddComponent<ArcadeCanvas>();
        view.raycastTarget=false;
        view.board=root;
        view.born=Time.frameCount;
        view.title=scene.name=="Opening Screen";
        view.credits=end;
        view.body=Resources.Load<Font>("Barlow/Barlow-Bold");
        view.display=Resources.Load<Font>("Barlow/Barlow-BlackItalic");
        view.sound=layer.AddComponent<ArcadeSound>();
        // The player reports a distinct load mode at boot. Only additive scenes own a local loop.
        view.sound.UseSoundtrack(soundtrack,mode!=LoadSceneMode.Additive);
#if UNITY_WEBGL && !UNITY_EDITOR
        Debug.Log($"Overlap Web loaded {scene.name} at {Screen.width} x {Screen.height}");
#endif
        if (root)
        {
            root.Changed+=view.React;
            root.FocusStarted+=view.sound.Slow;
        }
        if (!sized && Application.platform==RuntimePlatform.OSXPlayer)
        {
            sized=true;
            var args=System.Environment.GetCommandLineArgs();
            if (System.Array.IndexOf(args,"-screen-fullscreen")<0 && System.Array.IndexOf(args,"-screen-width")<0)
                Screen.SetResolution(Display.main.systemWidth,Display.main.systemHeight,FullScreenMode.FullScreenWindow);
        }
    }

    protected override void OnDestroy()
    {
        if (board)
        {
            board.Changed-=React;
            board.FocusStarted-=sound.Slow;
        }
        base.OnDestroy();
    }

    private static void DisplayMode()
    {
        int w=Display.main.systemWidth,h=Display.main.systemHeight;
        if (Screen.fullScreen) Screen.SetResolution((int)(w*.82f),(int)(h*.82f),FullScreenMode.Windowed);
        else Screen.SetResolution(w,h,FullScreenMode.FullScreenWindow);
    }

    // Stop input before TetrisRoot consumes a queued tick in LateUpdate.
    private void Update()
    {
        if (title || leaving || Time.frameCount<=born || !board || board.Game==null) return;
        if (Keyboard.current?.escapeKey.wasPressedThisFrame==true || Keyboard.current?.pKey.wasPressedThisFrame==true ||
            Gamepad.current?.startButton.wasPressedThisFrame==true)
        {
            GameManager.Instance.TogglePause();
            selection=0;
        }
    }

    private void LateUpdate()
    {
        if (leaving || (!credits && !title && (!board || board.Game==null))) return;
        var game=title||credits?null:board.Game;
        bool paused=game?.State==RoundState.Paused;
        if (!paused && !reduced) time+=Time.unscaledDeltaTime;
        scale=Mathf.Max(.01f,Mathf.Min(Screen.width/1200f,Screen.height/900f));
        width=Screen.width/scale;
        mid=width*.5f;
        canvas.scaleFactor=scale;
        vertices.Clear(); indices.Clear(); used=0;
        var pointer=Mouse.current;
        mouse=pointer==null?Vector2.negativeInfinity:pointer.position.ReadValue()/scale;
        mouse.y=450+Screen.height/(2*scale)-mouse.y;
        bool ready=Time.frameCount>born;
        click=ready && pointer!=null && pointer.leftButton.wasPressedThisFrame;
        var k=ready?Keyboard.current:null;
        var pad=ready?Gamepad.current:null;
        bool enter=k?.enterKey.wasPressedThisFrame==true || k?.numpadEnterKey.wasPressedThisFrame==true;
        bool space=k?.spaceKey.wasPressedThisFrame==true;
        bool start=pad?.startButton.wasPressedThisFrame==true;
        confirm=enter || pad?.buttonSouth.wasPressedThisFrame==true;
        if (k?.f11Key.wasPressedThisFrame==true) DisplayMode();
        bool musicHover=Mathf.Abs(mouse.x-(width-74))<57 && Mathf.Abs(mouse.y-41)<32;
        if ((click && musicHover) || k?.mKey.wasPressedThisFrame==true) sound.ToggleMusic();
        if (credits)
        {
            MusicButton(musicHover);
            SetVerticesDirty();
            return;
        }
        int stage = title ? 0 : game.Finished ? board.Run?.Result.StagesCleared ?? 0 : game.Streak;
        if (!title && (board.Transition == Change.LevelStart || board.Transition == Change.TrialComplete)
            && board.TransitionProgress*TetrisRoot.HandoffSeconds < ScratchAt) stage--;
        World(Mathf.Max(0,stage),title);
        if (title)
        {
            Title();
            if (space || pad?.buttonSouth.wasPressedThisFrame==true) Open(1);
            else if (enter || start) Open(2);
            else if (k?.cKey.wasPressedThisFrame==true) Open(3);
        }
        else
        {
            var manager=GameManager.Instance;
            if (k?.rKey.wasPressedThisFrame==true) manager.RestartGame();
            paused=game.State==RoundState.Paused;
            if (paused)
            {
                if (k?.upArrowKey.wasPressedThisFrame==true || pad?.dpad.up.wasPressedThisFrame==true) selection=(selection+5)%6;
                if (k?.downArrowKey.wasPressedThisFrame==true || pad?.dpad.down.wasPressedThisFrame==true) selection=(selection+1)%6;
                PauseMenu(manager);
            }
            else if (board.Transition == Change.LevelStart || board.Transition == Change.TutorialComplete ||
                     board.Transition == Change.TrialComplete)
            {
                Celebrate(game);
            }
            else if (game.Finished && !board.Transition.HasValue)
            {
                Results(board.Run?.Result ?? default,game.State==RoundState.Results,manager,space);
            }
            else
            {
                Arena(game);
                if (game.Tutorial && (space || pad?.buttonEast.wasPressedThisFrame==true)) manager.EndTutorial();
            }
        }
        MusicButton(musicHover);
        for(int i=used;i<labels.Count;i++) labels[i].enabled=false;
        SetVerticesDirty();
    }

    private void MusicButton(bool hover)
    {
        float x=width-74,y=41;
        bool on=ArcadeSound.MusicOn;
        Color tint=hover?White:on?Aqua:Pink;
        Round(x-55,y-27,110,54,13,tint);
        Round(x-52,y-24,104,48,10,Ink);
        // Joined notes and a slash keep the mute state readable without colour.
        float note=x-22;
        Dot(note-12,y+10,6,tint);
        Dot(note+7,y+6,6,tint);
        Line(note-8,y+10,note-8,y-10,4,tint);
        Line(note+11,y+6,note+11,y-14,4,tint);
        Line(note-10,y-9,note+13,y-14,6,tint);
        if(!on)
        {
            Line(note-17,y-15,note+16,y+16,9,Ink);
            Line(note-17,y-15,note+16,y+16,4,White);
        }
        Round(x+5,y-16,34,32,5,Night);
        Label("M",x+22,y-1,21,White,true);
    }

    private void Open(int index)
    {
        if(leaving) return;
        leaving=true;
        SceneManager.LoadSceneAsync(index);
    }

    private bool Button(string text,float x,float y,float w,Color tint,bool selected=false)
    {
        bool hot=Mathf.Abs(mouse.x-x)<w/2 && Mathf.Abs(mouse.y-y)<29;
        bool lit=hot||selected;
        Box(x-w/2-5,y-23,w,58,Ink,10);
        Box(x-w/2-5,y-29,w,58,lit?White:tint,10);
        Label(text,x,y-2,24,Ink,true);
        return (hot && click) || (selected && confirm);
    }

    private void Title()
    {
        float lift=Mathf.Sin(time*2.7f)*6;
        float offset=Mathf.Min(mid-97,555);
        for(int side=-1;side<=1;side+=2)
        {
            float x=mid+side*offset, y=327+lift*side;
            Token(x,y,101,side<0);
        }
        Cluster(Shape.Plus,mid-offset+75,127+lift,38);
        Cluster(Shape.Square,mid+offset-71,132-lift,46);
        Cluster(Shape.Hook,mid-offset+7,513-lift,46);
        Cluster(Shape.ZigZag,mid+offset-7,520+lift,46);
        Box(mid-181,134,354,37,Ink,8);
        Label("T W O   P L A Y E R   A R C A D E",mid,151,18,White);
        int size=Mathf.Min(198,Mathf.FloorToInt((offset-75)*.47f));
        for(int i=5;i>=0;i--)
            Label("OVERLAP",mid-i*2,311+i*4,size,i==0?White:i==1?Pink:Ink,true);
        Box(mid-306,449,604,53,Ink,12);
        Label("BUILD THE PATH.   CLIMB IT.   SWAP ROLES.",mid,473,26,Aqua,true);
        if(Button("SPACE     /     LEARN TO PLAY",mid,649,396,Gold)) Open(1);
        if(Button("ENTER     /     START RUN",mid,727,396,Aqua)) Open(2);
        Label("ONE KEYBOARD    /    TWO GAMEPADS",mid,800,18,Lilac);
        Label("C    CREDITS",112,850,19,White);
        Label("F11    DISPLAY",width-118,850,19,White);
        if(click && mouse.y>822 && mouse.x<199) Open(3);
        if(click && mouse.y>822 && mouse.x>width-200) DisplayMode();
    }

    private void PauseMenu(GameManager manager)
    {
        Box(0,-1000,width,2900,Alpha(Ink,.68f));
        Label("PAUSED",mid,149,104,White,true);
        Label("UP / DOWN    SELECT      ENTER    CONFIRM",mid,236,19,Lilac);
        if(Button("RESUME      /      ESC",mid,315,470,Aqua,selection==0)) manager.TogglePause();
        if(Button(ArcadeSound.MusicOn?"MUSIC      ON":"MUSIC      OFF",mid,390,470,Lilac,selection==1)) sound.ToggleMusic();
        if(Button(ArcadeSound.EffectsOn?"SOUND FX      ON":"SOUND FX      OFF",mid,465,470,Lilac,selection==2)) sound.ToggleEffects();
        if(Button(reduced?"MOTION      REDUCED":"MOTION      FULL",mid,540,470,Lilac,selection==3)) reduced=!reduced;
        if(Button("RESTART RUN",mid,615,470,Gold,selection==4)) manager.RestartStageRun();
        if(Button("MAIN MENU     /     R",mid,690,470,Pink,selection==5)) manager.RestartGame();
        Label("F11     SWITCH DISPLAY MODE",mid,788,20,White);
        if(click && Mathf.Abs(mouse.y-788)<30 && Mathf.Abs(mouse.x-mid)<178) DisplayMode();
    }

    private static string Clock(long ms) => $"{ms/60000:00}:{ms/1000%60:00}.{ms%1000/100}";

    private void Results(RunResult score,bool won,GameManager manager,bool space)
    {
        Box(0,-1000,width,2900,Alpha(Ink,.66f));
        Label(won?"TRIAL COMPLETE":"RUN OVER",mid,180,102,White,true);
        Label($"STAGES CLEARED     {score.StagesCleared:00}",mid,293,33,Aqua,true);
        Label(Clock(score.AdjustedMs),mid,395,102,Gold,true);
        Label($"TIME   {Clock(score.ElapsedMs)}      BONUS   -{score.BonusMs/1000f:0.#}s      PENALTY   +{score.PenaltyMs/1000f:0.#}s",mid,493,23,White);
        Label("LAST CLEAR     "+(score.StagesCleared==0?"--":Clock(score.LastClearAdjustedMs)),mid,544,21,Lilac);
        if(Button("SPACE     /     TRY AGAIN",mid,653,390,Gold) || space || confirm) manager.RetryRun();
        if(Button("R     /     MAIN MENU",mid,734,390,Aqua)) manager.RestartGame();
    }
}
