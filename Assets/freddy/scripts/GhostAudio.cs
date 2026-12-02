using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class GhostAudio : MonoBehaviour
{
    public Transform target;
    public AudioClip heartbeat;
    public AudioClip seeYou;

    public float maxRange = 25f;     // heartbeat starts here
    public float hearRange = 8f;     // hears player through walls
    public float sightRange = 20f;   // sees player in front
    public float slowInterval = 2f;
    public float fastInterval = 0.25f;

    AudioSource src;
    float timer;
    bool spotted;

    void Start()
    {
        src = GetComponent<AudioSource>();
        src.spatialBlend = 1f;
    }

    void Update()
    {
        if (target == null) return;

        float dist = Vector3.Distance(transform.position, target.position);

        // Hearing
        bool hears = dist < hearRange;

        // Sight
        bool sees = false;
        if (dist < sightRange)
        {
            Vector3 eyes = transform.position + Vector3.up * 1.5f;
            Vector3 targetPos = target.position + Vector3.up * 1.5f;
            Vector3 dir = (targetPos - eyes).normalized;

            if (Vector3.Dot(transform.forward, dir) > 0.5f &&
                Physics.Raycast(eyes, dir, out RaycastHit hit, sightRange))
            {
                sees = hit.transform.root == target.root;
            }
        }

        // "I can see you!" once per detection
        bool detected = hears || sees;
        if (detected && !spotted)
        {
            spotted = true;
            src.PlayOneShot(seeYou);
        }
        if (!detected) spotted = false;

        // Heartbeat: closer = faster
        if (dist < maxRange)
        {
            float t = Mathf.InverseLerp(maxRange, 0f, dist); // 0 far, 1 close
            float interval = Mathf.Lerp(slowInterval, fastInterval, t);

            timer -= Time.deltaTime;
            if (timer <= 0f)
            {
                src.PlayOneShot(heartbeat);
                timer = interval;
            }
        }
        else
        {
            timer = 0f;
        }
    }
}