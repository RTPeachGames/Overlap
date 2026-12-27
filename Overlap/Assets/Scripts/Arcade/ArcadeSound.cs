using System;
using System.Collections;
using UnityEngine;
using Overlap.Simulation;

// Render a 16-bar loop in short slices on desktop. Web imports the same score at build time.
// The iterator survives scene transitions. Notes are in semitones from A4.
public sealed class ArcadeSound : MonoBehaviour
{
    private const int Rate = 24000;
    private static IEnumerator song;
    private static AudioClip loop;
    private AudioSource music, fx, scratch;
    private AudioClip hop, bump, shot, aim, focus, win, loss;
    public static bool MusicOn { get; private set; } = true;
    public static bool EffectsOn { get; private set; } = true;

#if UNITY_WEBGL && !UNITY_EDITOR
    public static AudioClip WebClip(string id)
    {
        var clip = Resources.Load<AudioClip>("WebMix/"+id);
        if (!clip) Debug.LogError($"Missing WebMix/{id}. Build via scripts/web.py.");
        else if (clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
        return clip;
    }
#endif

    private void Awake()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        loop = WebClip("Afterglow");
#else
        if (!loop && song == null) song = Compose();
#endif
        music = gameObject.AddComponent<AudioSource>();
        music.loop = true;
        music.volume = .54f;
        music.mute = !MusicOn;
        fx = gameObject.AddComponent<AudioSource>();
        fx.volume = .55f;
        PrepareCues();
    }

    private void Start()
    {
        // The serialized Switch source lives under an inactive AudioManager.
        // Borrow its clip without re-enabling the old audio hierarchy.
        var manager = GameManager.Instance;
        if (!manager || !manager.switchSound || !manager.switchSound.clip) return;
        scratch = gameObject.AddComponent<AudioSource>();
        scratch.playOnAwake = false;
        scratch.volume = .46f;
        scratch.clip = manager.switchSound.clip;
        if (scratch.clip.loadState == AudioDataLoadState.Unloaded) scratch.clip.LoadAudioData();
    }

    private void PrepareCues()
    {
        hop = Cue("Hop", .11f, 450, 830);
        bump = Cue("Rim", .085f, 165, 79);
        shot = Cue("Launch", .28f, 630, 67, .22f);
        aim = Cue("Aim", .07f, 295, 340);
        focus = Cue("Focus", .49f, 622, 155);
        win = Cue("Handoff", .76f, 523, 1046, chord: true);
        loss = Cue("Fall", .64f, 310, 64);
    }

#if UNITY_EDITOR
    // Reuse the desktop score and effects when preparing a browser player.
    public static AudioClip[] RenderForWeb()
    {
        var obj = new GameObject("Web mix");
        try
        {
            obj.SetActive(false);
            var synth = obj.AddComponent<ArcadeSound>();
            synth.PrepareCues();
            var composer = Compose();
            while (composer.MoveNext()) { }
            var clips = new[] { loop, synth.hop, synth.bump, synth.shot, synth.aim,
                synth.focus, synth.win, synth.loss, TimeKnotView.CreateChime() };
            loop = null;
            return clips;
        }
        finally { DestroyImmediate(obj); }
    }
#endif

    private void Update()
    {
        if (music.clip) return;
#if UNITY_WEBGL && !UNITY_EDITOR
        if (!loop || loop.loadState != AudioDataLoadState.Loaded) return;
#else
        if (!loop)
        {
            double deadline = Time.realtimeSinceStartupAsDouble+.002;
            do
            {
                if (!song.MoveNext()) { song = null; break; }
            }
            while (Time.realtimeSinceStartupAsDouble < deadline);
            if (!loop) return;
        }
#endif
        music.clip = loop;
        music.Play();
#if UNITY_WEBGL && !UNITY_EDITOR
        Debug.Log($"Overlap Web music {loop.loadState} {loop.samples} samples, playing {music.isPlaying}");
#endif
    }

    public void ToggleMusic() { MusicOn = !MusicOn; music.mute = !MusicOn; }
    public void ToggleEffects()
    {
        EffectsOn = !EffectsOn;
        if (scratch) scratch.mute = !EffectsOn;
    }

    public void SwitchRoles()
    {
        if (scratch && EffectsOn) scratch.Play();
    }

    public void Slow() { if (EffectsOn) fx.PlayOneShot(focus); }

    private float lastBump = -1;
    public void Play(GridEvent e, bool fire)
    {
        if (!EffectsOn) return;
        switch (e.Kind)
        {
            case Change.ShooterMove: fx.PlayOneShot(aim,.33f); break;
            case Change.Spawn:
                if (e.Position.Y < GridSimulation.SpawnRow) fx.PlayOneShot(shot);
                break;
            case Change.Step: fx.PlayOneShot(hop,.7f); break;
            case Change.Reset when fire: fx.PlayOneShot(loss,.73f); break;
            case Change.Blocked:
            case Change.Reset:
                if (Time.time-lastBump > .36f) { lastBump = Time.time; fx.PlayOneShot(bump,.6f); }
                break;
            case Change.Goal: fx.PlayOneShot(win); break;
            case Change.Death: fx.PlayOneShot(loss); break;
        }
    }

#if !UNITY_WEBGL || UNITY_EDITOR
    private void OnDestroy()
    {
        Destroy(hop); Destroy(bump); Destroy(shot); Destroy(aim);
        Destroy(focus); Destroy(win); Destroy(loss);
    }

#endif

    private static AudioClip Clip(string name,float[] pcm,int channels)
    {
        var clip = AudioClip.Create(name,pcm.Length/channels,channels,Rate,false);
        clip.SetData(pcm,0);
        return clip;
    }

    private static AudioClip Cue(string name,float length,float from,float to,float noise=0,bool chord=false)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        return WebClip(name);
#else
        var samples = new float[(int)(Rate*length)];
        double phase=0;
        var random = new System.Random(5);
        for (int i=0;i<samples.Length;i++)
        {
            double t = (double)i/samples.Length;
            double f = chord ? from*Math.Pow(2,Math.Floor(t*4)/3) : to+(from-to)*(1-t)*(1-t);
            phase += f*2*Math.PI/Rate;
            double tone = Math.Sin(phase)+.25*Math.Sin(phase*2)+noise*(random.NextDouble()*2-1);
            samples[i]=(float)(.45*tone*Math.Min(1,i/96.0)*(1-t)*(1-t));
        }
        return Clip(name,samples,1);
#endif
    }

    private static IEnumerator Compose()
    {
        const int eighth = Rate/4;
        var pcm = new float[eighth*128*2];
        int[] bass = { -28,-24,-21,-26 }; // F, A, C, G
        int[] lead = { 7,12,16,19, 16,12,7,9, 12,7,4,0, 4,7,9,4 };
        var random = new System.Random(45);
        for (int n=0;n<128;n++)
        {
            int root = bass[n/8%4];
            double hz = 440*Math.Pow(2,root/12.0);
            double third = n/8%4==1 ? 1.1892 : 1.2599;
            double note = 440*Math.Pow(2,(lead[(n+n/32*5)%16]-12)/12.0);
            for (int i=0;i<eighth;i++)
            {
                double t=(double)i/Rate, bar=(n%8)*.25+t, p=2*Math.PI*hz*bar;
                double env=Math.Min(1,t*120)*Math.Min(1,(.25-t)*70);
                double hiss=random.NextDouble()*2-1;
                double drums=.075*hiss*Math.Exp(-t*(n%2==1?47:110));
                if (n%2==0) drums+=.38*Math.Sin(310*t+7*(1-Math.Exp(-44*t)))*Math.Exp(-16*t);
                if (n%4==2) drums+=.18*(hiss+.55*Math.Sin(1110*t))*Math.Exp(-21*t);
                double sub=.18*(Math.Sin(p)+.36*Math.Sin(2*p))*Math.Exp(-5*t);
                double pluck=.098*(Math.Sin(2*Math.PI*note*t)+.25*Math.Sin(4*Math.PI*note*t))*Math.Exp(-12*t);
                double swell=.062*Math.Sin(Math.PI*bar*.5)*(.7+.3*Math.Sin(Math.PI*4*bar-1));
                for (int channel=0;channel<2;channel++)
                {
                    double detune=channel==0?.998:1.002;
                    double bed=swell*(Math.Sin(2*p*detune)+Math.Sin(2*p*third*detune)+Math.Sin(3*p*detune));
                    int index=((n*eighth+i)*2)+channel;
                    pcm[index]+=(float)(bed+env*(drums+sub+pluck));
                    pcm[(index+eighth*3*2)%pcm.Length]+=(float)(env*pluck*(channel==n%2?.54:.16));
                }
            }
            yield return null;
        }
        loop = Clip("Afterglow",pcm,2);
    }
}
