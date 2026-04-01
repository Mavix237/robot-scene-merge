using UnityEngine;
using System.Collections;

// Attach to the MachinePistol GameObject in DestructibleTest.
// Parent it to the right hand controller anchor so it follows the player's hand.
// Right trigger fires — raycasts forward and kills any DroneEnemy it hits.
public class GunShooter : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Empty GameObject at the barrel tip — ray fires from here. Falls back to controller position if empty.")]
    public Transform gunTip;

    [Header("Shooting")]
    public float fireRate   = 0.15f;   // seconds between shots
    public float rayDistance = 30f;
    public LayerMask droneLayer;       // set to the layer your drones are on

    [Header("Muzzle Flash (optional)")]
    public Light          muzzleLight;      // a Point Light on the barrel tip
    public ParticleSystem muzzleParticles;
    public float          flashDuration = 0.05f;

    [Header("Bullet")]
    [Tooltip("Drag your laser bolt prefab here")]
    public GameObject bulletPrefab;

    [Header("Audio")]
    public AudioClip shootSound;
    [Range(0f, 1f)]
    public float volume = 0.6f;

    AudioSource audioSource;
    float       lastShotTime;
    Transform   trackingSpace;

    void Start()
    {
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake  = false;
        audioSource.spatialBlend = 1f;

        var rig = FindAnyObjectByType<OVRCameraRig>();
        if (rig != null) trackingSpace = rig.trackingSpace;

        if (muzzleLight != null) muzzleLight.enabled = false;
    }

    void Update()
    {
        if (OVRInput.Get(OVRInput.Button.SecondaryIndexTrigger))
        {
            if (Time.time - lastShotTime >= fireRate)
            {
                lastShotTime = Time.time;
                Fire();
            }
        }
    }

    void Fire()
    {
        Vector3 origin, direction;
        GetRayOriginAndDirection(out origin, out direction);

        // Audio
        if (shootSound != null)
            audioSource.PlayOneShot(shootSound, volume);

        // Muzzle flash
        if (muzzleLight != null || muzzleParticles != null)
            StartCoroutine(DoMuzzleFlash());

        // Spawn laser bolt
        Bullet bullet = null;
        if (bulletPrefab != null)
        {
            GameObject b = Instantiate(bulletPrefab, origin, Quaternion.LookRotation(direction));
            bullet = b.GetComponent<Bullet>();
        }

        // Raycast — instant hit detection
        if (Physics.Raycast(origin, direction, out RaycastHit hit, rayDistance, droneLayer))
        {
            // Snap bolt to impact point
            if (bullet != null) bullet.ImpactAt(hit.point);

            DroneEnemy drone = hit.collider.GetComponentInParent<DroneEnemy>();
            if (drone != null)
                drone.Die();
        }
    }

    IEnumerator DoMuzzleFlash()
    {
        if (muzzleLight     != null) muzzleLight.enabled = true;
        if (muzzleParticles != null) muzzleParticles.Play();

        yield return new WaitForSeconds(flashDuration);

        if (muzzleLight != null) muzzleLight.enabled = false;
    }

    void GetRayOriginAndDirection(out Vector3 origin, out Vector3 direction)
    {
        if (gunTip != null)
        {
            origin    = gunTip.position;
            direction = gunTip.forward;
            return;
        }

        Vector3    localPos = OVRInput.GetLocalControllerPosition(OVRInput.Controller.RTouch);
        Quaternion localRot = OVRInput.GetLocalControllerRotation(OVRInput.Controller.RTouch);

        if (trackingSpace != null)
        {
            origin    = trackingSpace.TransformPoint(localPos);
            direction = (trackingSpace.rotation * localRot) * Vector3.forward;
        }
        else
        {
            origin    = localPos;
            direction = localRot * Vector3.forward;
        }
    }
}
