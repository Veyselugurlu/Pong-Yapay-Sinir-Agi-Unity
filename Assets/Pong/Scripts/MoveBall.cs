using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Lecture MoveBall script, updated for Unity 6.3: Rigidbody2D.linearVelocity instead of velocity and the
/// Input System instead of Input.GetKeyDown. It also tells the Brain when the ball is saved or missed.
/// </summary>
public class MoveBall : MonoBehaviour
{
    Vector3 ballStartPosition;
    Rigidbody2D rb;
    float speed = 400;
    public AudioSource blip;
    public AudioSource blop;
    public Brain brain; // optional: counts saved / missed balls

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        ballStartPosition = transform.position;
        ResetBall();
    }

    void OnCollisionEnter2D(Collision2D col)
    {
        if (col.gameObject.CompareTag("backwall"))
        {
            blop.Play();
            if (brain != null) brain.numMissed++;
        }
        else
        {
            blip.Play();
            if (brain != null && col.gameObject == brain.paddle) brain.numSaved++;
        }
    }

    public void ResetBall()
    {
        transform.position = ballStartPosition;
        rb.linearVelocity = Vector2.zero;
        Vector3 dir = new Vector3(Random.Range(100, 300), Random.Range(-100, 100), 0).normalized;
        rb.AddForce(dir * speed);
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
            ResetBall();
    }
}
