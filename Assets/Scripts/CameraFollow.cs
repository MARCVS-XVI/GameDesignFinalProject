using UnityEngine;
using UnityEngine.InputSystem;

public class CameraFollow : MonoBehaviour
{
    [Header("Target")]
    public Transform target;
    public Vector3 offset = new Vector3(0, 10, -8);
    public float lookHeight = 1f;

    [Header("Intro Pan")]
    public bool playIntro = true;
    public Transform[] introPoints;      // camera position + rotation at each stop
    public float introDuration = 8f;
    public float blendTime = 1.5f;       // glide from the last stop to the follow view
    public bool allowSkip = true;        // any key skips the pan

    [Header("Smoothing")]
    public float followSmoothTime = 0.12f;
    public float zoomSpeed = 8f;

    [Header("Collision")]
    public LayerMask obstacleMask = ~0;
    public float cameraRadius = 0.3f;
    public float minDistance = 3f;

    [Header("UI Shown After Intro")]
    public GameObject[] hideDuringIntro;   // StatusText, Instructions, DizzinessText...
    public bool IntroFinished { get; private set; }

    [Header("Debug")]
    public bool debugLogs = true;

    private enum Phase { Intro, Blend, Follow }
    private Phase phase;
    private float phaseTimer;
    private Vector3 blendFromPos;
    private Quaternion blendFromRot;
    private PlayerController playerController;

    private Vector3 velocity;
    private float currentDistance;
    private Vector3 smoothedFocus;
    private Collider lastBlocker;
    private static readonly RaycastHit[] hitBuffer = new RaycastHit[16];

    void Start()
    {
        currentDistance = offset.magnitude;

        if (target == null)
        {
            Debug.LogError("[Camera] No target assigned. Drag the Player into the Target slot.", this);
            FinishIntro();
            return;
        }

        smoothedFocus = target.position;

        bool canIntro = playIntro && introPoints != null && introPoints.Length >= 2;
        phase = canIntro ? Phase.Intro : Phase.Follow;

        if (canIntro)
        {
            SetUIVisible(false);

            // lock player input while the camera pans
            playerController = target.GetComponent<PlayerController>();
            if (playerController != null) playerController.enabled = false;
        }
        else
        {
            FinishIntro();
        }

        if (debugLogs)
            Debug.Log("[Camera] Following '" + target.name + "' | intro " + canIntro, this);
    }

    void LateUpdate()
    {
        if (target == null) return;

        // always keep the follow position up to date so the blend has a target
        ComputeFollowPose(out Vector3 followPos, out Quaternion followRot);

        switch (phase)
        {
            case Phase.Intro:
            {
                phaseTimer += Time.deltaTime;

                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(phaseTimer / introDuration));
                EvaluatePath(t, out Vector3 pos, out Quaternion rot);
                transform.SetPositionAndRotation(pos, rot);

                bool skip = allowSkip && Keyboard.current != null &&
                            Keyboard.current.anyKey.wasPressedThisFrame;

                if (phaseTimer >= introDuration || skip)
                {
                    phase = Phase.Blend;
                    phaseTimer = 0f;
                    blendFromPos = transform.position;
                    blendFromRot = transform.rotation;

                    if (playerController != null) playerController.enabled = true;
                }
                break;
            }

            case Phase.Blend:
            {
                phaseTimer += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(phaseTimer / Mathf.Max(0.01f, blendTime)));

                transform.SetPositionAndRotation(
                    Vector3.Lerp(blendFromPos, followPos, t),
                    Quaternion.Slerp(blendFromRot, followRot, t));

                if (t >= 1f)
                {
                    phase = Phase.Follow;
                    FinishIntro();
                }

                break;
            }

            default:
                transform.SetPositionAndRotation(followPos, followRot);
                break;
        }
    }

    // moves along the intro points in order, easing at the very start and end
    private void EvaluatePath(float t, out Vector3 pos, out Quaternion rot)
    {
        int n = introPoints.Length;
        float scaled = t * (n - 1);
        int i = Mathf.Min((int)scaled, n - 2);
        float f = scaled - i;

        pos = Vector3.Lerp(introPoints[i].position, introPoints[i + 1].position, f);
        rot = Quaternion.Slerp(introPoints[i].rotation, introPoints[i + 1].rotation, f);
    }

    // follow + collision logic, returns the pose instead of applying it
    private void ComputeFollowPose(out Vector3 pos, out Quaternion rot)
    {
        smoothedFocus = Vector3.SmoothDamp(smoothedFocus, target.position, ref velocity, followSmoothTime);

        Vector3 focusPoint = smoothedFocus + Vector3.up * lookHeight;
        Vector3 direction = offset.normalized;
        float desiredDistance = offset.magnitude;
        float allowedDistance = desiredDistance;
        Collider blockedBy = null;

        int count = Physics.SphereCastNonAlloc(focusPoint, cameraRadius, direction, hitBuffer,
            desiredDistance, obstacleMask, QueryTriggerInteraction.Ignore);

        for (int i = 0; i < count; i++)
        {
            RaycastHit h = hitBuffer[i];
            if (h.transform.IsChildOf(target)) continue;
            if (h.collider.CompareTag("Gear")) continue;
            if (h.collider.CompareTag("Enemy")) continue;   // enemies don't push the camera in
            if (h.collider.attachedRigidbody != null) continue;
            if (h.distance <= 0f) continue;

            float d = Mathf.Max(h.distance, minDistance);
            if (d < allowedDistance)
            {
                allowedDistance = d;
                blockedBy = h.collider;
            }
        }

        if (debugLogs && blockedBy != lastBlocker)
        {
            if (blockedBy != null)
                Debug.Log("[Camera] Blocked by '" + blockedBy.name + "' at distance " + allowedDistance.ToString("F1"), blockedBy);
            else
                Debug.Log("[Camera] Clear again");
        }

        lastBlocker = blockedBy;

        currentDistance = Mathf.Lerp(currentDistance, allowedDistance, zoomSpeed * Time.deltaTime);

        pos = focusPoint + direction * currentDistance;
        rot = Quaternion.LookRotation(focusPoint - pos);
    }

    private void FinishIntro()
    {
        IntroFinished = true;
        SetUIVisible(true);

        if (playerController != null) playerController.enabled = true;
    }

    private void SetUIVisible(bool visible)
    {
        if (hideDuringIntro == null) return;

        foreach (GameObject go in hideDuringIntro)
        {
            if (go != null) go.SetActive(visible);
        }
    }
}