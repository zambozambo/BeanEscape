using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>One source of run state. UI and sound observe this component.</summary>
[DefaultExecutionOrder(-1000)]
public sealed class PaperGameSession : MonoBehaviour
{
    public enum RunState { Ready, Playing, Paused, Won, Lost }
    public static PaperGameSession Instance { get; private set; }
    public static bool CanSimulate => Instance == null || Instance.State == RunState.Playing;
    public RunState State { get; private set; } = RunState.Ready;
    public float Elapsed { get; private set; }
    public int Collected { get; private set; }
    [SerializeField] private float targetSeconds = 90f;
    public float TargetSeconds => targetSeconds;
    public event Action<RunState> StateChanged;

    private static bool restartPlaying;
    private void Start(){if(restartPlaying){restartPlaying=false;Begin();}}
    private void Awake() { Instance = this; Time.timeScale = 1f; }
    private void Update()
    {
        var keyboard = Keyboard.current;
        if(keyboard!=null){
            if(keyboard.rKey.wasPressedThisFrame){Restart();return;}
            if(keyboard.enterKey.wasPressedThisFrame && State==RunState.Ready) Begin();
            if(keyboard.escapeKey.wasPressedThisFrame){var view=UnityEngine.Object.FindAnyObjectByType<PaperGameView>();if(view!=null&&view.InWebPreview)view.ExitWebPreview();else TogglePause();}
        }
        if (State == RunState.Playing) Elapsed += Time.deltaTime;
    }
    private void LateUpdate()
    {
        // Movement and fatal collisions run first; a death on the final frame wins precedence.
        if (State == RunState.Playing && Elapsed >= targetSeconds) Finish(true);
    }
    public void Begin() { if (State == RunState.Ready) SetState(RunState.Playing); }
    public void TogglePause()
    {
        if (State == RunState.Playing) SetState(RunState.Paused);
        else if (State == RunState.Paused) SetState(RunState.Playing);
    }
    public void RegisterPickup() { if (CanSimulate) Collected++; }
    public void Finish(bool won)
    {
        if (State == RunState.Won || State == RunState.Lost) return;
        SetState(won ? RunState.Won : RunState.Lost);
    }
    public void Restart()
    {
        Time.timeScale = 1f;
        restartPlaying=true;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
    private void SetState(RunState state)
    {
        State = state;
        Time.timeScale = state == RunState.Paused || state == RunState.Won || state == RunState.Lost ? 0f : 1f;
        StateChanged?.Invoke(state);
    }
    private void OnApplicationFocus(bool focused)
    {
        if (!focused && State == RunState.Playing && !Application.isEditor) SetState(RunState.Paused);
    }
    private void OnDestroy()
    {
        if (Instance == this) { Instance = null; Time.timeScale = 1f; }
    }
}

