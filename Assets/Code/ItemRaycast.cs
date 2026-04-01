using UnityEngine;

// Attach to RightHandAnchor (or LeftHandAnchor).
// Shoots a ray forward, draws a laser line, and interacts with DebrisItems and InsertButton.
[RequireComponent(typeof(LineRenderer))]
public class ItemRaycast : MonoBehaviour
{
    [Header("Ray Settings")]
    public float rayDistance = 5f;
    public LayerMask debrisLayer;

    [Header("Line Colors")]
    public Color idleColor    = new Color(0.4f, 0.8f, 1f, 0.6f);
    public Color hitColor     = new Color(0f,   1f,   0.4f, 1f);
    public Color buttonColor  = new Color(1f,   0.9f, 0f,   1f);  // yellow when pointing at button

    [Header("Hold Offset")]
    public Vector3 holdOffset = new Vector3(0f, -0.05f, 0.1f);

    LineRenderer line;
    DebrisItem   hoveredItem;
    DebrisItem   heldItem;
    InsertButton hoveredButton;

    public DebrisItem HeldItem => heldItem;

    void Awake()
    {
        line = GetComponent<LineRenderer>();
        line.positionCount = 2;
        line.startWidth    = 0.004f;
        line.endWidth      = 0.001f;
        line.useWorldSpace = true;
        line.material      = new Material(Shader.Find("Sprites/Default"));
    }

    void Update()
    {
        CastRay();
        HandleInput();
    }

    void CastRay()
    {
        line.enabled = true;
        Vector3 origin    = transform.position;
        Vector3 direction = transform.forward;
        line.SetPosition(0, origin);

        if (Physics.Raycast(origin, direction, out RaycastHit hit, rayDistance, debrisLayer))
        {
            // Check what we hit
            InsertButton button = hit.collider.GetComponent<InsertButton>();
            DebrisItem   item   = hit.collider.GetComponent<DebrisItem>();

            // Update button hover
            if (button != hoveredButton)
            {
                if (hoveredButton != null) hoveredButton.SetHighlight(false);
                hoveredButton = button;
                if (hoveredButton != null) hoveredButton.SetHighlight(true);
            }

            // Only hover items when not holding something
            hoveredItem = (heldItem == null) ? item : null;

            line.SetPosition(1, hit.point);

            if (hoveredButton != null)
            {
                line.startColor = buttonColor;
                line.endColor   = buttonColor;
            }
            else if (hoveredItem != null)
            {
                line.startColor = hitColor;
                line.endColor   = hitColor;
            }
            else
            {
                SetIdleRay(origin, direction);
            }
        }
        else
        {
            if (hoveredButton != null) { hoveredButton.SetHighlight(false); hoveredButton = null; }
            hoveredItem = null;
            SetIdleRay(origin, direction);
        }
    }

    void SetIdleRay(Vector3 origin, Vector3 direction)
    {
        line.SetPosition(1, origin + direction * rayDistance);
        line.startColor = idleColor;
        line.endColor   = new Color(idleColor.r, idleColor.g, idleColor.b, 0f);
    }

    void HandleInput()
    {
        bool pressed = OVRInput.GetDown(OVRInput.Button.SecondaryIndexTrigger)
                    || OVRInput.GetDown(OVRInput.Button.SecondaryHandTrigger);

        if (!pressed) return;

        // Button takes priority — works even while holding an item
        if (hoveredButton != null)
        {
            hoveredButton.Press();
            return;
        }

        if (heldItem != null)
        {
            // Drop the item
            heldItem.transform.SetParent(null);
            heldItem = null;
            return;
        }

        if (hoveredItem != null)
        {
            PickUp(hoveredItem);
        }
    }

    void PickUp(DebrisItem item)
    {
        heldItem = item;

        Rigidbody rb = item.GetComponent<Rigidbody>();
        if (rb != null) rb.isKinematic = true;

        item.transform.SetParent(transform);
        item.transform.localPosition = holdOffset;
        item.transform.localRotation = Quaternion.identity;

        item.Interact();
    }
}
