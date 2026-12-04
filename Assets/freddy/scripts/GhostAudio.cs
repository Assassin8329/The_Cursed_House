using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class GhostAudio : MonoBehaviour
{
    public Transform target;
    public AudioClip heartbeat;
    public AudioClip seeYou;

    public float maxRange = 25f;     // heartbeat starts here
    public float detectRange = 8f;   // "I can see you!" triggers here
    public float slowInterval = 2f;
    public float fastInterval = 0.25f;

    AudioSource src;
    float timer;
    bool spotted;

    void Start()
    {
        src = GetComponent<AudioSource>();
        src.spatialBlend = 1f;

        if (target == null)
        {
            var found = GameObject.FindGameObjectWithTag("Player");
            if (found) target = found.transform;
        }
    }

    void Update()
    {
        if (target == null) return;

        float dist = Vector3.Distance(transform.position, target.position);

        // "I can see you!" once per approach
        bool close = dist < detectRange;
        if (close && !spotted)
        {
            spotted = true;
            if (seeYou) src.PlayOneShot(seeYou);
        }
        if (!close) spotted = false;

        // Heartbeat: closer = faster
        if (dist < maxRange)
        {
            float t = Mathf.InverseLerp(maxRange, 0f, dist);
            float interval = Mathf.Lerp(slowInterval, fastInterval, t);

            timer -= Time.deltaTime;
            if (timer <= 0f)
            {
                if (heartbeat) src.PlayOneShot(heartbeat);
                timer = interval;
            }
        }
        else
        {
            timer = 0f;
        }
    }
}