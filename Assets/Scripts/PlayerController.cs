using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;
using System.Collections.Generic;
public class PlayerController : MonoBehaviour
{
    [Header("Main Camera")]
    [SerializeField] private Camera mainCam;

    [Header("Area Border")]
    public Collider areaBounds;

    [Header("Player Movement")]
    [SerializeField] private float maxSpeed = 6.0f;
    [SerializeField] private float movementAccel = 40.0f;
    [SerializeField] private float movementDecay = 25.0f;
    [SerializeField] private float dashLength = 6.0f;
    [SerializeField] private float dashTime = 0.25f;
    [SerializeField] private float dashCooldown = 0.5f;

    [Header("Gear Movement Speed")]
    [SerializeField] private GearLoadout gearLoadout;

    private bool invulnerable = false;
    private bool canDash = true;
    private bool dashing = false;
    private bool canMove = true;

    [SerializeField] private GameObject mainWeapon;
    private InputAction mouseDir;
    private InputAction inputMoveDir;
    private InputAction dashButton;
    private Vector2 movementDir;
    private Vector3 playerDashTrans;

    [Header("Spinning and Dizziness")]
    [SerializeField] private float dizzinessTolerance = 360f; // degrees per second
    [SerializeField] private float dizzinessSmoothTime = 0.25f;
    private Quaternion previousSpinRotation;
    private float smoothedSpinSpeed;
    [SerializeField] private RectTransform dizzinessBar;
    [SerializeField] private float width;
    [SerializeField] private float height;
    private float dizziness; //should be on the range of 0 to 1, but can go outside 1 if too dizzy
    private List<float> spins;
    private bool readyAddSpin = true;
    private bool overcomeWithDizziness = false;

    [Header("Player Sword")]
    [SerializeField] private float swordWeight = 50f;
    [SerializeField] private float maxSwordInirtiaAddition = 5.0f;
    [SerializeField] private float swordInertiaDecay = 18f;

    private Quaternion prevSwordRotation;
    private Vector3 swordInertia;
    private float prevSwingSpeed;

    [Header("Player Gear")]
    [SerializeField] private GameObject gearAttack1;
    [SerializeField] private GameObject gearAttack2;
    [SerializeField] private GameObject gearAttack3;    

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Awake()
    {

        mouseDir = InputSystem.actions.FindAction("MousePos");
        inputMoveDir = InputSystem.actions.FindAction("Move");
        dashButton = InputSystem.actions.FindAction("Dash", true);

        if (gearLoadout == null)
        {
            gearLoadout = GetComponent<GearLoadout>();

            if (gearLoadout == null)
                gearLoadout = GetComponentInParent<GearLoadout>();

            if (gearLoadout == null)
                gearLoadout = GetComponentInChildren<GearLoadout>(true);
        }


        movementDir = new Vector3(0,0,0);

        prevSwordRotation = mainWeapon.transform.rotation;
        swordInertia = Vector3.zero;
        prevSwingSpeed = 0.0f;

        playerDashTrans = new Vector3(0,0,0);
        
        previousSpinRotation = transform.rotation;

        spins = new List<float>();

        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null) rb.maxDepenetrationVelocity = 2f;
    }

    //sword faces mouse
    void SwordFaceMouse()
    {
        if (Mouse.current == null || mainCam == null)
            return;

        Vector2 mousePosition = Mouse.current.position.ReadValue();
        Ray ray = mainCam.ScreenPointToRay(mousePosition);

        Plane plane = new Plane(Vector3.up, transform.position);

        if (plane.Raycast(ray, out float distance))
        {
            Vector3 target = ray.GetPoint(distance);

            if ((target - transform.position).sqrMagnitude > 0.001f)
                transform.LookAt(target);
        }
    }

    private void SampleSpin()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        Quaternion current = transform.rotation;

        Vector3 oldForward = Vector3.ProjectOnPlane(
            previousSpinRotation * Vector3.forward, Vector3.up);
        Vector3 newForward = Vector3.ProjectOnPlane(
            current * Vector3.forward, Vector3.up);

        if (oldForward.sqrMagnitude > 0.0001f &&
            newForward.sqrMagnitude > 0.0001f)
        {
            float degreesThisFrame = Vector3.SignedAngle(
                oldForward, newForward, Vector3.up);

            float spinSpeed = Mathf.Abs(degreesThisFrame) / dt;
            float blend = 1f - Mathf.Exp(-dt / dizzinessSmoothTime);

            smoothedSpinSpeed = Mathf.Lerp(smoothedSpinSpeed, spinSpeed, blend);
            dizziness = smoothedSpinSpeed / dizzinessTolerance;

            UpdateDizzinessUI();
        }

        if(dizziness > 1.10f)
        {overcomeWithDizziness = true;}
        if(overcomeWithDizziness && dizziness < .75f)
        {
            overcomeWithDizziness = false;
        }
        previousSpinRotation = current;
    }

    private Vector3 GetSwordWeightTrans()
    {
        float dt = Time.deltaTime;
        float swingSpeed = Quaternion.Angle(prevSwordRotation, mainWeapon.transform.rotation) * Mathf.Deg2Rad / dt;
        Debug.Log(swingSpeed);



        prevSwordRotation = mainWeapon.transform.rotation;

        // Player's forward direction 
        Vector3 forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
        
        swordInertia *= Mathf.Exp(-swordInertiaDecay * dt);

        //testing clamp version
        swingSpeed = Mathf.Clamp(swingSpeed, 0.0f, 100.0f);

        if(swingSpeed < prevSwingSpeed)
        {
    
            Vector3 addToSwordInirtia = forward * Mathf.Sin(Mathf.PI /2.0f * 0.01f*(prevSwingSpeed - swingSpeed)) * swordWeight * 10.0f * dt;
            if(addToSwordInirtia.magnitude > maxSwordInirtiaAddition)
            {
                addToSwordInirtia *= maxSwordInirtiaAddition/addToSwordInirtia.magnitude;
            }
            swordInertia += addToSwordInirtia;
        }
        // Faster swings produce a stronger forward pull.
        prevSwingSpeed = swingSpeed;
        return swordInertia;
    }

    private void Movement()
    {
        //player input movement
        float dt = Time.deltaTime;
        float movementDirMag = movementDir.magnitude;
        
        movementDir -= movementDir.normalized * movementDecay * dt;
        movementDir += movementAccel * inputMoveDir.ReadValue<Vector2>() * dt;

        float currentSpeed = gearLoadout != null
            ? gearLoadout.GetMovementSpeed(maxSpeed)
            : maxSpeed;


        if (overcomeWithDizziness)
        {
            movementDir += new Vector2(Random.Range(-1f, 1f), Random.Range(-1f, 1f));
        }
        if(movementDirMag > maxSpeed)
        {
            movementDir *= (maxSpeed/movementDirMag);
        }

        Vector3 playerTrans = new Vector3(
                    movementDir.x * currentSpeed * Time.deltaTime,
                    0,
                    movementDir.y * currentSpeed * Time.deltaTime);

        //dash nonsense
        if (canDash && !overcomeWithDizziness && dashButton.IsPressed() && inputMoveDir.ReadValue<Vector2>().magnitude >= .05f)
        {
            StartCoroutine(StartDashTimer(dashCooldown));
        }
        if(dashing)
        {
            transform.Translate(playerDashTrans * dashLength / dashTime * dt, Space.World);
            return;
        }

        //normal translation
        transform.Translate(
            playerTrans +
            GetSwordWeightTrans() * Time.deltaTime,
            Space.World
        );
    }


    // Update is called once per frame
    void Update()
    {
        Debug.Log(dizziness);
        //should be ordered swordFaceMouse then Movement    
        if(!overcomeWithDizziness)
        {
            SwordFaceMouse();
        }
        
        SampleSpin();
        
        if(canMove)
        {
        Movement();
        }

        KeepInBounds();
    }

    private IEnumerator MakeInvulnerableForFrames(float seconds)
    {
        invulnerable = true;
        yield return new WaitForSeconds(seconds);
        invulnerable = false;
    }

    private IEnumerator StartDashTimer(float cooldown)
    {
        dashing = true;
        canDash = false;
        invulnerable = true;
        playerDashTrans = new Vector3(inputMoveDir.ReadValue<Vector2>().x, 0, inputMoveDir.ReadValue<Vector2>().y);
        playerDashTrans = playerDashTrans.normalized;
        yield return new WaitForSeconds(dashTime);
        dashing = false;
        invulnerable = false;
        yield return new WaitForSeconds(cooldown);
        canDash = true;
        playerDashTrans = new Vector3(0,0,0);
        
    }

    private void UpdateDizzinessUI()
    {
        dizzinessBar.sizeDelta = new Vector2(width*dizziness, height);
    }

    public bool GetDashing()
    {
        return dashing;
    }
    public bool GetInvulnerable()
    {
        return invulnerable;
    }
    public float GetSwingSpeed()
    {
        if(dashing)
        {return -75.0f;}
        return prevSwingSpeed;
    }

    private void KeepInBounds()
    {
        if (areaBounds == null) return;

        Vector3 p = transform.position;
        Vector3 closest = areaBounds.ClosestPoint(p);

        if (closest != p)
        {
            closest.y = p.y;   // only clamp sideways
            transform.position = closest;
        }
    }
//end of class
}