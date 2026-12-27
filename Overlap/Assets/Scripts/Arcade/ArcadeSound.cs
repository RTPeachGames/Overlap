using System;
using UnityEngine;
using Overlap.Simulation;

public sealed class ArcadeSound : MonoBehaviour
{
    private const int Rate = 24000;
    private static AudioSource sharedMusic;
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
        fx = gameObject.AddComponent<AudioSource>();
        fx.volume = .55f;
        PrepareCues();
    }

    // Opening and Game serialize the jam loop. Practice inherits it from Opening.
    // Carry only the music across loads, leaving the old input graphs behind.
    public void UseSoundtrack(AudioSource original, bool singleScene)
    {
        if (singleScene && sharedMusic)
        {
            music = sharedMusic;
            return;
        }
        if (!original) return;
        if (singleScene)
        {
            var player = new GameObject("Overlap music");
            DontDestroyOnLoad(player);
            music = sharedMusic = player.AddComponent<AudioSource>();
        }
        else music = gameObject.AddComponent<AudioSource>();

        music.playOnAwake = false;
        music.loop = true;
        music.volume = original.volume;
        music.mute = !MusicOn;
        music.clip = original.clip;
        if (music.clip.loadState == AudioDataLoadState.Unloaded) music.clip.LoadAudioData();
        music.Play();
#if UNITY_WEBGL && !UNITY_EDITOR
        Debug.Log($"Overlap Web music {music.clip.name} {music.clip.loadState} {music.clip.samples} samples");
#endif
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
    // Reuse the desktop effects when preparing a browser player.
    public static AudioClip[] RenderForWeb()
    {
        var obj = new GameObject("Web mix");
        try
        {
            obj.SetActive(false);
            var synth = obj.AddComponent<ArcadeSound>();
            synth.PrepareCues();
            return new[] { synth.hop, synth.bump, synth.shot, synth.aim,
                synth.focus, synth.win, synth.loss, TimeKnotView.CreateChime() };
        }
        finally { DestroyImmediate(obj); }
    }
#endif

    public void ToggleMusic()
    {
        MusicOn = !MusicOn;
        if (music) music.mute = !MusicOn;
    }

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
            case Change.HeartCollected: fx.PlayOneShot(win,.78f); break;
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
}
