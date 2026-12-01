using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class Mac6Controller : MonoBehaviour
{
    public Transform cameraPivot;
    public float walkSpeed = 1.12f;
    public float runSpeed = 4.9f;
    public float jumpHeight = 1f;
    public float airGrace = 0.12f;
    public float mouseSensitivity = 0.15f;
    public float gravity = -20f;
    public float minPitch = -25f;
    public float maxPitch = 50f;
    public float moveDamp = 0.1f;
    public float knockSpeed = 3f;
    public float cameraFollowSpeed = 8f;
    public AnimationCurve poseForwardSpeed = DefaultPoseCurve();

    CharacterController controller;
    Animator animator;
    Mac6Ragdoll ragdoll;
    Vector3 pivotRestPosition;
    Vector3 lastVelocity;
    int waveLayer;
    float verticalVelocity;
    float airTime;
    float pitch;
    float ragdollYaw;
    bool karateOn;
    bool poseWalking;
    float lastPoseDistance;
    float walkBackRemaining;

    static AnimationCurve DefaultPoseCurve()
    {
        AnimationCurve curve = new AnimationCurve(
            new Keyframe(0f, 1.12f),
            new Keyframe(2f, 1.12f),
            new Keyframe(2.15f, 0.7f),
            new Keyframe(2.4f, 0.55f),
            new Keyframe(2.5f, 0.1f),
            new Keyframe(2.55f, 0f));

        for (int i = 0; i < curve.length; i++)
        {
            curve.SmoothTangents(i, 0f);
        }

        return curve;
    }

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        ragdoll = GetComponent<Mac6Ragdoll>();
        animator = GetComponentInChildren<Animator>();
        animator.applyRootMotion = false;
        waveLayer = Mathf.Max(0, animator.GetLayerIndex("UpperBody"));
        if (animator.layerCount > 1)
        {
            animator.SetLayerWeight(waveLayer, 1f);
        }

        if (cameraPivot != null)
        {
            pivotRestPosition = cameraPivot.localPosition;
        }

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void SetPoseWalking(bool value)
    {
        poseWalking = value;
    }

    bool Ragdolled
    {
        get { return ragdoll != null && ragdoll.IsActive; }
    }

    void Update()
    {
        Keyboard keyboard = Keyboard.current;
        Mouse mouse = Mouse.current;
        if (keyboard == null || mouse == null)
        {
            return;
        }

        if (keyboard.escapeKey.wasPressedThisFrame)
        {
            bool wasLocked = Cursor.lockState == CursorLockMode.Locked;
            Cursor.lockState = wasLocked ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = wasLocked;
        }

        if (Cursor.lockState == CursorLockMode.Locked)
        {
            Look(mouse);
        }

        if (keyboard.xKey.wasPressedThisFrame)
        {
            ToggleRagdoll();
            return;
        }

        if (Ragdolled)
        {
            return;
        }

        AnimatorStateInfo baseState = animator.GetCurrentAnimatorStateInfo(0);
        bool inJump = baseState.IsName("JumpStart") || baseState.IsName("InAir") || baseState.IsName("JumpLand");

        float poseTime = PoseTime();
        bool poseActive = poseTime >= 0f;
        if (!poseActive)
        {
            poseWalking = false;
        }

        float h = (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f);
        float v = (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f);
        Vector3 input = Vector3.ClampMagnitude(new Vector3(h, 0f, v), 1f);

        if (poseActive)
        {
            input = Vector3.zero;
        }

        if (input.sqrMagnitude > 0.01f)
        {
            karateOn = false;
            walkBackRemaining = 0f;
        }
        else if (!poseActive && !inJump && walkBackRemaining <= 0f)
        {
            Actions(keyboard);
        }

        if (!poseActive && keyboard.eKey.wasPressedThisFrame)
        {
            TriggerWave();
        }

        bool jump = keyboard.spaceKey.wasPressedThisFrame && !poseActive && !inJump && !karateOn && walkBackRemaining <= 0f && controller.isGrounded;

        Move(input, keyboard.leftShiftKey.isPressed, poseTime, jump);
        animator.SetBool("Karate", karateOn);
    }

    void LateUpdate()
    {
        if (cameraPivot == null)
        {
            return;
        }

        float blend = 1f - Mathf.Exp(-cameraFollowSpeed * Time.deltaTime);

        if (Ragdolled)
        {
            Vector3 target = ragdoll.HipsPosition + Vector3.up * 0.3f;
            cameraPivot.position = Vector3.Lerp(cameraPivot.position, target, blend);
            cameraPivot.rotation = Quaternion.Euler(pitch, transform.eulerAngles.y + ragdollYaw, 0f);
        }
        else
        {
            cameraPivot.localPosition = Vector3.Lerp(cameraPivot.localPosition, pivotRestPosition, blend);
        }
    }

    void ToggleRagdoll()
    {
        if (ragdoll == null)
        {
            return;
        }

        if (ragdoll.IsActive)
        {
            if (ragdoll.CanRecover)
            {
                ragdoll.Recover();
                ragdollYaw = 0f;
                verticalVelocity = 0f;
                karateOn = false;
                poseWalking = false;
                walkBackRemaining = 0f;
                lastPoseDistance = 0f;
                lastVelocity = Vector3.zero;
            }
            return;
        }

        karateOn = false;
        poseWalking = false;
        walkBackRemaining = 0f;
        ragdoll.Activate(lastVelocity + transform.forward * knockSpeed);
    }

    float PoseTime()
    {
        AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
        if (state.IsName("Pose"))
        {
            return state.normalizedTime * state.length;
        }

        if (animator.IsInTransition(0))
        {
            AnimatorStateInfo next = animator.GetNextAnimatorStateInfo(0);
            if (next.IsName("Pose"))
            {
                return next.normalizedTime * next.length;
            }
        }

        return -1f;
    }

    void Look(Mouse mouse)
    {
        Vector2 delta = mouse.delta.ReadValue() * mouseSensitivity;
        bool ragdolled = Ragdolled;

        if (ragdolled)
        {
            ragdollYaw += delta.x;
        }
        else
        {
            transform.Rotate(0f, delta.x, 0f);
        }

        if (cameraPivot == null)
        {
            return;
        }

        pitch = Mathf.Clamp(pitch - delta.y, minPitch, maxPitch);
        if (!ragdolled)
        {
            cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }
    }

    void Move(Vector3 input, bool running, float poseTime, bool jump)
    {
        bool backwards = input.z < 0f;
        running = running && !backwards;

        float speed = running ? runSpeed : walkSpeed;
        Vector3 velocity = transform.TransformDirection(input) * speed;
        float move = input.magnitude * (running ? 2f : 1f);
        if (backwards)
        {
            move = -move;
        }

        if (poseTime >= 0f)
        {
            float poseSpeed = poseWalking ? poseForwardSpeed.Evaluate(poseTime) : 0f;
            velocity = transform.forward * poseSpeed;
            lastPoseDistance += poseSpeed * Time.deltaTime;
            move = 0f;
        }
        else if (walkBackRemaining > 0f)
        {
            velocity = -transform.forward * walkSpeed;
            walkBackRemaining -= walkSpeed * Time.deltaTime;
            move = -1f;
        }

        if (jump)
        {
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            airTime = airGrace;
            animator.SetTrigger("Jump");
        }
        else if (controller.isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }

        verticalVelocity += gravity * Time.deltaTime;
        velocity.y = verticalVelocity;
        controller.Move(velocity * Time.deltaTime);
        lastVelocity = velocity;

        if (controller.isGrounded)
        {
            airTime = 0f;
        }
        else
        {
            airTime += Time.deltaTime;
        }

        animator.SetBool("Grounded", airTime < airGrace);
        animator.SetFloat("Move", move, moveDamp, Time.deltaTime);
    }

    void TriggerWave()
    {
        if (animator.GetCurrentAnimatorStateInfo(waveLayer).IsName("Wave") || animator.IsInTransition(waveLayer))
        {
            return;
        }

        animator.SetTrigger("Wave");
    }

    void Actions(Keyboard keyboard)
    {
        if (keyboard.qKey.wasPressedThisFrame)
        {
            karateOn = false;
            lastPoseDistance = 0f;
            animator.SetTrigger("Pose");
        }

        if (keyboard.rKey.wasPressedThisFrame)
        {
            karateOn = !karateOn;
        }

        if (keyboard.bKey.wasPressedThisFrame && lastPoseDistance > 0.05f)
        {
            karateOn = false;
            walkBackRemaining = lastPoseDistance;
            lastPoseDistance = 0f;
        }
    }
}
