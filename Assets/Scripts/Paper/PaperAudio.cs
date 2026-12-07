using System.Collections.Generic;
using UnityEngine;

/// <summary>Small reusable 2D voice pool; every voice uses the same master gain.</summary>
public sealed class PaperAudio : MonoBehaviour
{
    private readonly Dictionary<string, AudioClip[]> clips = new Dictionary<string, AudioClip[]>();
    private readonly Dictionary<string, int> next = new Dictionary<string, int>();
    private readonly Dictionary<string, float> last = new Dictionary<string, float>();
    private readonly AudioSource[] voices = new AudioSource[3];
    public float Level { get; private set; }
    public bool Muted { get; private set; }
    private void Awake()
    {
        Level = PlayerPrefs.GetFloat("Paper.SfxVolume", .65f);
        Muted = PlayerPrefs.GetInt("Paper.SfxMute", 0) == 1;
        for (int i = 0; i < voices.Length; i++)
        {
            voices[i] = gameObject.AddComponent<AudioSource>();
            voices[i].playOnAwake = false;
            voices[i].spatialBlend = 0f;
        }
        foreach (string cue in new[] { "ui", "pickup", "sprint", "bump", "stun", "warning", "win", "lose" })
        {
            clips[cue] = new[] { Resources.Load<AudioClip>("Paper/Audio/Source/" + cue), Resources.Load<AudioClip>("Paper/Audio/Source/" + cue + "-b") };
            next[cue] = 0;
        }
    }
    public void SetLevel(float level)
    {
        Level = Mathf.Clamp01(level);
        PlayerPrefs.SetFloat("Paper.SfxVolume", Level);
        foreach (var source in voices) if (source != null) source.volume = Gain;
    }
    public void ToggleMute()
    {
        Muted = !Muted;
        PlayerPrefs.SetInt("Paper.SfxMute", Muted ? 1 : 0);
        if (Muted) StopAll(); else Play("ui");
    }
    private float Gain => Muted ? 0f : Level * Level * .5f;
    public void Play(string cue)
    {
        if (Muted || Gain <= 0f || !clips.ContainsKey(cue)) return;
        float cooldown = cue == "sprint" ? .75f : cue == "warning" ? 1f : .1f;
        if (last.TryGetValue(cue, out float at) && Time.unscaledTime - at < cooldown) return;
        last[cue] = Time.unscaledTime;
        var clip = clips[cue][next[cue]];
        next[cue] = 1 - next[cue];
        if (clip == null) return;
        AudioSource source = voices[0];
        foreach (var voice in voices) if (!voice.isPlaying) { source = voice; break; }
        source.Stop(); source.clip = clip; source.volume = Gain; source.Play();
    }
    public void StopAll() { foreach (var source in voices) if (source != null) source.Stop(); }
    private void OnApplicationFocus(bool focused) { if (!focused) StopAll(); }
}
