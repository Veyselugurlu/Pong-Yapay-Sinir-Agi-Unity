using System.Collections;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

/// <summary>
/// Command-line switches for a standalone build (does nothing without them):
///   -lr 0.11            learning rate
///   -bounce 1           bounce raycast improvement on
///   -static 1           control run: the network does not move the paddle
///   -tanhDerivative 1   extension: use the tanh derivative in back propagation
///   -serve 1            each point is a new serve: the ball restarts in a random direction after it
///                       reaches the paddle or the back wall (or after 8 s without either)
///   -freezeAfter 300    stop training after 300 game seconds (test the learned weights)
///   -seed 3             reproducible run
///   -duration 600       game seconds to play, then quit
///   -interval 30        log every n game seconds
///   -out run.csv        CSV log
///   -timeScale 1        game speed (frames are fixed at 60 per game second)
///   -recordFrames dir -recordEvery 4 -recordCount 300   save screenshots for the animation
/// </summary>
[DefaultExecutionOrder(-100)] // before Brain.Awake, so the seed is set first
public class PongExperiment : MonoBehaviour
{
    public Brain brain;

    float duration, interval;
    string outPath;
    readonly StringBuilder csv = new StringBuilder("time_s,saved,missed,save_rate,window_saved,window_missed,window_save_rate,training_samples,stuck_resets\n");

    // Serve mode: every point starts with a new serve, so the ball cannot settle into one repeating path
    bool serve;
    MoveBall ballMover;
    float lastEvents, lastEventTime;
    int stuckResets;
    const float StuckSeconds = 8f;

    void Awake()
    {
        string[] a = System.Environment.GetCommandLineArgs();
        if (brain == null) brain = FindAnyObjectByType<Brain>();
        bool any = false;

        if (Num(a, "-lr", out float lr)) { brain.learningRate = lr; any = true; }
        if (Num(a, "-bounce", out float b)) { brain.useBounceRaycast = b > 0; any = true; }
        if (Num(a, "-seed", out float s)) { brain.seed = (int)s; any = true; }
        if (Num(a, "-static", out float st) && st > 0) { brain.enabled = false; any = true; }
        if (Num(a, "-tanhDerivative", out float td)) { ANN.useTanhDerivative = td > 0; any = true; }
        if (Num(a, "-timeScale", out float ts)) Time.timeScale = ts;
        if (Num(a, "-serve", out float sv) && sv > 0) { serve = true; any = true; ballMover = brain.ball.GetComponent<MoveBall>(); }
        outPath = Str(a, "-out");
        duration = Num(a, "-duration", out float d) ? d : 0f;
        interval = Num(a, "-interval", out float iv) ? iv : 30f;

        string frames = Str(a, "-recordFrames");
        if (any || duration > 0 || frames != null)
            Time.captureFramerate = 60; // fixed game time per frame: runs are repeatable and independent of PC speed

        if (Num(a, "-freezeAfter", out float fz)) { any = true; StartCoroutine(FreezeAt(fz)); }
        if (duration > 0) StartCoroutine(Log());
        if (frames != null)
            StartCoroutine(Record(frames, Num(a, "-recordEvery", out float e) ? (int)e : 4,
                                  Num(a, "-recordCount", out float c) ? (int)c : 300));
    }

    void Update()
    {
        if (!serve) return;
        float events = brain.numSaved + brain.numMissed;
        if (events != lastEvents)
        {
            lastEvents = events;
            lastEventTime = Time.time;
            ballMover.ResetBall();          // next serve
        }
        else if (Time.time - lastEventTime > StuckSeconds)
        {
            lastEventTime = Time.time;
            stuckResets++;
            ballMover.ResetBall();          // the ball reached neither side for 8 s
        }
    }

    IEnumerator FreezeAt(float t)
    {
        while (Time.time < t) yield return null;
        brain.learning = false; // from now on the network only predicts with the weights it has learned
    }

    IEnumerator Log()
    {
        float lastSaved = 0, lastMissed = 0;
        for (float t = interval; t <= duration + 0.001f; t += interval)
        {
            while (Time.time < t) yield return null;
            float ws = brain.numSaved - lastSaved, wm = brain.numMissed - lastMissed;
            lastSaved = brain.numSaved; lastMissed = brain.numMissed;
            string F(float v) => v.ToString("0.####", CultureInfo.InvariantCulture);
            csv.Append($"{F(t)},{F(brain.numSaved)},{F(brain.numMissed)},{F(brain.SaveRate)},{F(ws)},{F(wm)}," +
                       $"{F(ws + wm > 0 ? ws / (ws + wm) : 0)},{brain.trainingSamples},{stuckResets}\n");
        }
        if (outPath != null)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outPath)));
            File.WriteAllText(outPath, csv.ToString());
        }
        Application.Quit();
    }

    static IEnumerator Record(string dir, int every, int count)
    {
        Directory.CreateDirectory(dir);
        for (int saved = 0, frame = 0; saved < count; frame++)
        {
            yield return new WaitForEndOfFrame();
            if (frame % every != 0) continue;
            Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(dir, $"frame_{saved:0000}.png"), shot.EncodeToPNG());
            Destroy(shot);
            saved++;
        }
        Application.Quit();
    }

    static string Str(string[] a, string name)
    {
        int i = System.Array.IndexOf(a, name);
        return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
    }

    static bool Num(string[] a, string name, out float value) =>
        float.TryParse(Str(a, name), NumberStyles.Float, CultureInfo.InvariantCulture, out value);
}
