using UnityEngine;

// Attach to your bullet prefab.
// Moves forward at speed, despawns after maxDistance or lifetime.
// Hit detection is handled by GunShooter raycast — this is purely visual.
public class Bullet : MonoBehaviour
{
    [Tooltip("Travel speed in metres per second")]
    public float speed       = 60f;
    [Tooltip("Despawn after this many metres")]
    public float maxDistance = 40f;

    Vector3 startPos;

    void Start()
    {
        startPos = transform.position;
    }

    void Update()
    {
        transform.position += transform.forward * speed * Time.deltaTime;

        if (Vector3.Distance(startPos, transform.position) >= maxDistance)
            Destroy(gameObject);
    }

    // Called by GunShooter when the raycast confirms a drone hit —
    // moves the bullet straight to impact and destroys it there.
    public void ImpactAt(Vector3 worldPos)
    {
        transform.position = worldPos;
        Destroy(gameObject);
    }
}
