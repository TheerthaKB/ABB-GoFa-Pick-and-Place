// Camera-relative WASD movement for the worker (Left Shift = run).
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
#define GOFA_NEW_INPUT
#endif
using UnityEngine;
#if GOFA_NEW_INPUT
using UnityEngine.InputSystem;
#endif

public class HumanMovement : MonoBehaviour
{
    public float speed = 1.3f;          // walk (m/s)
    public float runSpeed = 2.8f;
    public float acceleration = 6f;
    public float turnSpeed = 540f;      // deg/s
    public float areaLimit = 11f;       // stay on the floor

    Vector3 velocity;
    GoFaCell.Safety.WorkerAnimator anim;

    void Start() { anim = GetComponent<GoFaCell.Safety.WorkerAnimator>(); }

    void Update()
    {
        float x = 0f, z = 0f; bool run = false;
#if GOFA_NEW_INPUT
        Keyboard k = Keyboard.current;
        if (k != null)
        {
            x = (k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0);
            z = (k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0);
            run = k.leftShiftKey.isPressed;
        }
#else
        x = (Input.GetKey(KeyCode.D) ? 1 : 0) - (Input.GetKey(KeyCode.A) ? 1 : 0);
        z = (Input.GetKey(KeyCode.W) ? 1 : 0) - (Input.GetKey(KeyCode.S) ? 1 : 0);
        run = Input.GetKey(KeyCode.LeftShift);
#endif
        Vector3 forward = Vector3.forward, right = Vector3.right;
        Camera cam = Camera.main;
        if (cam != null)
        {
            forward = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
            right = Vector3.ProjectOnPlane(cam.transform.right, Vector3.up).normalized;
        }
        Vector3 wanted = Vector3.ClampMagnitude(right * x + forward * z, 1f) * (run ? runSpeed : speed);
        velocity = Vector3.MoveTowards(velocity, wanted, acceleration * Time.deltaTime);

        Vector3 p = transform.position + velocity * Time.deltaTime;
        p.x = Mathf.Clamp(p.x, -areaLimit, areaLimit);
        p.z = Mathf.Clamp(p.z, -areaLimit, areaLimit);
        transform.position = p;

        if (velocity.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(velocity), turnSpeed * Time.deltaTime);
        if (anim != null) anim.CurrentSpeed = velocity.magnitude;
    }
}
