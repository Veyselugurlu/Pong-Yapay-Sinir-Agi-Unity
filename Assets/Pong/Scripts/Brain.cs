using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Lecture Brain script (Brain_sc): a 6-input, 1-output neural network moves the paddle.
/// The training target is found with a raycast from the ball along its velocity to the back wall (layer 9).
/// Unity 6.3 changes: Rigidbody2D.linearVelocity, file named after the class (Brain.cs).
/// Additions for the report: Inspector settings, the bounce raycast improvement (lecture slides 16-17),
/// a seed, statistics and an on-screen info box.
/// </summary>
public class Brain : MonoBehaviour
{
    public GameObject paddle;
    public GameObject ball;
    Rigidbody2D brb;    // ball's rigid body
    float yvel;         // y velocity
    float paddleMinY = 8.8f;
    float paddleMaxY = 17.4f;
    float paddleMaxSpeed = 15;
    public float numSaved = 0;  // number of balls saved
    public float numMissed = 0; // number of balls missed

    [Header("Network")]
    [Tooltip("Learning rate (lecture: 0.11, then try 0.001)")]
    public double learningRate = 0.11;
    [Tooltip("Improvement: if the ball first hits a top/bottom wall, follow the bounce to find where it will reach the back wall")]
    public bool useBounceRaycast = false;
    [Tooltip("0 = random start; any other value repeats the same run")]
    public int seed = 0;
    [Tooltip("Off = the weights are frozen: the network only predicts, the target (dy) is not used")]
    public bool learning = true;

    [Header("Info")]
    public bool showInfo = true;
    public int trainingSamples;

    ANN ann;
    const int BackwallLayer = 9;

    void Awake()
    {
        if (seed != 0) Random.InitState(seed); // same initial weights and same ball directions
    }

    void Start()
    {
        ann = new ANN(6, 1, 1, 4, learningRate);
        brb = ball.GetComponent<Rigidbody2D>();
    }

    List<double> Run(double bx, double by, double bvx, double bvy,
                     double px, double py, double pv, bool train)
    {
        List<double> inputs = new List<double>();
        List<double> outputs = new List<double>();
        inputs.Add(bx);
        inputs.Add(by);
        inputs.Add(bvx);
        inputs.Add(bvy);
        inputs.Add(px);
        inputs.Add(py);
        outputs.Add(pv);
        if (train)
            return ann.Train(inputs, outputs);
        else
            return ann.CalcOutput(inputs, outputs);
    }

    void Update()
    {
        float posy = Mathf.Clamp(paddle.transform.position.y + (yvel * Time.deltaTime * paddleMaxSpeed),
                                 paddleMinY, paddleMaxY);
        paddle.transform.position = new Vector3(paddle.transform.position.x, posy, paddle.transform.position.z);

        if (TryPredictBackwallHit(out Vector2 target))
        {
            float dy = target.y - paddle.transform.position.y;
            List<double> output = Run(ball.transform.position.x, ball.transform.position.y,
                                      brb.linearVelocity.x, brb.linearVelocity.y,
                                      paddle.transform.position.x, paddle.transform.position.y,
                                      dy, learning);
            yvel = (float)output[0];
            if (learning) trainingSamples++;
        }
        else
            yvel = 0;
    }

    /// <summary>
    /// Where will the ball reach the back wall? Lecture version: one raycast along the velocity.
    /// Improvement: if that ray hits a top/bottom wall instead, reflect it there and cast once more.
    /// </summary>
    bool TryPredictBackwallHit(out Vector2 target)
    {
        target = Vector2.zero;
        int layerMask = 1 << BackwallLayer;
        RaycastHit2D hit = Physics2D.Raycast(ball.transform.position, brb.linearVelocity, 1000, layerMask);
        if (hit.collider == null) return false;

        if (hit.collider.CompareTag("backwall"))
        {
            target = hit.point;
            return true;
        }

        if (useBounceRaycast && hit.collider.CompareTag("tops"))
        {
            Vector2 reflected = Vector2.Reflect(brb.linearVelocity, hit.normal);
            Vector2 start = hit.point + hit.normal * 0.01f; // leave the wall so the ray does not hit it again
            RaycastHit2D bounce = Physics2D.Raycast(start, reflected, 1000, layerMask);
            if (bounce.collider != null && bounce.collider.CompareTag("backwall"))
            {
                target = bounce.point;
                return true;
            }
        }
        return false;
    }

    public float SaveRate => numSaved + numMissed > 0 ? numSaved / (numSaved + numMissed) : 0f;

    void OnGUI()
    {
        if (!showInfo) return;
        var style = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, fontSize = 18 };
        GUI.Box(new Rect(10, 10, 460, 82),
            $"Kurtarılan: {numSaved}   Kaçırılan: {numMissed}   Başarı: %{SaveRate * 100:0}\n" +
            $"Öğrenme hızı: {learningRate:0.####}   Sekme ışını: {(useBounceRaycast ? "açık" : "kapalı")}\n" +
            $"Eğitim örneği: {trainingSamples}", style);
    }
}
