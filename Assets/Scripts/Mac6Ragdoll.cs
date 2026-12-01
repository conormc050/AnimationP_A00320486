using UnityEngine;

public class Mac6Ragdoll : MonoBehaviour
{
    public Animator animator;
    public Transform hips;
    public Rigidbody[] bodies;
    public float blendDuration = 0.5f;
    public float minRagdollTime = 1f;
    public float groundProbeHeight = 1.5f;
    public LayerMask groundMask = ~0;

    CharacterController controller;
    Collider[] colliders;
    Transform[] bones;
    Quaternion[] savedRotations;
    Vector3 savedHipsPosition;
    Vector3 hipsForwardLocal;
    Vector3 hipsUpLocal;
    float activeTime;
    float blendTimer;
    bool blending;

    public bool IsActive { get; private set; }

    public bool CanRecover
    {
        get { return IsActive && Time.time - activeTime >= minRagdollTime; }
    }

    public Vector3 HipsPosition
    {
        get { return hips.position; }
    }

    void Awake()
    {
        controller = GetComponent<CharacterController>();

        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }

        if (hips == null)
        {
            hips = animator.GetBoneTransform(HumanBodyBones.Hips);
        }

        if (bodies == null || bodies.Length == 0)
        {
            bodies = GetComponentsInChildren<Rigidbody>();
        }

        colliders = new Collider[bodies.Length];
        for (int i = 0; i < bodies.Length; i++)
        {
            colliders[i] = bodies[i].GetComponent<Collider>();
        }

        bones = animator.GetComponentsInChildren<Transform>();
        savedRotations = new Quaternion[bones.Length];
        hipsForwardLocal = hips.InverseTransformDirection(animator.transform.forward);
        hipsUpLocal = hips.InverseTransformDirection(animator.transform.up);

        SetPhysics(false);
    }

    void SetPhysics(bool on)
    {
        for (int i = 0; i < bodies.Length; i++)
        {
            bodies[i].isKinematic = !on;
            bodies[i].detectCollisions = on;
            if (colliders[i] != null)
            {
                colliders[i].enabled = on;
            }
        }
    }

    public void Activate(Vector3 velocity)
    {
        if (IsActive)
        {
            return;
        }

        IsActive = true;
        blending = false;
        activeTime = Time.time;

        animator.enabled = false;
        controller.enabled = false;
        SetPhysics(true);

        for (int i = 0; i < bodies.Length; i++)
        {
            bodies[i].velocity = velocity;
            bodies[i].angularVelocity = Vector3.zero;
        }
    }

    public void Recover()
    {
        if (!IsActive)
        {
            return;
        }

        for (int i = 0; i < bodies.Length; i++)
        {
            bodies[i].velocity = Vector3.zero;
            bodies[i].angularVelocity = Vector3.zero;
        }

        SetPhysics(false);

        Vector3 hipsPosition = hips.position;
        Quaternion hipsRotation = hips.rotation;

        Vector3 facing = hips.TransformDirection(hipsForwardLocal);
        facing.y = 0f;
        if (facing.sqrMagnitude < 0.1f)
        {
            facing = hips.TransformDirection(hipsUpLocal);
            facing.y = 0f;
        }
        if (facing.sqrMagnitude < 0.0001f)
        {
            facing = transform.forward;
        }

        Vector3 ground = new Vector3(hipsPosition.x, transform.position.y, hipsPosition.z);
        RaycastHit hit;
        if (Physics.Raycast(hipsPosition + Vector3.up * groundProbeHeight, Vector3.down, out hit, groundProbeHeight + 3f, groundMask, QueryTriggerInteraction.Ignore))
        {
            ground.y = hit.point.y;
        }

        transform.SetPositionAndRotation(ground, Quaternion.LookRotation(facing.normalized, Vector3.up));
        hips.SetPositionAndRotation(hipsPosition, hipsRotation);

        for (int i = 0; i < bones.Length; i++)
        {
            savedRotations[i] = bones[i].localRotation;
        }
        savedHipsPosition = hips.localPosition;

        Physics.SyncTransforms();
        controller.enabled = true;
        animator.enabled = true;
        animator.SetBool("Karate", false);
        animator.SetFloat("Move", 0f);
        animator.Play("Locomotion", 0, 0f);
        if (animator.layerCount > 1)
        {
            animator.Play("Empty", 1, 0f);
        }

        IsActive = false;
        blending = true;
        blendTimer = 0f;
    }

    void LateUpdate()
    {
        if (!blending)
        {
            return;
        }

        blendTimer += Time.deltaTime;
        float k = Mathf.Clamp01(blendTimer / Mathf.Max(blendDuration, 0.01f));
        k = k * k * (3f - 2f * k);

        for (int i = 0; i < bones.Length; i++)
        {
            if (bones[i] == animator.transform)
            {
                continue;
            }
            bones[i].localRotation = Quaternion.Slerp(savedRotations[i], bones[i].localRotation, k);
        }
        hips.localPosition = Vector3.Lerp(savedHipsPosition, hips.localPosition, k);

        if (blendTimer >= blendDuration)
        {
            blending = false;
        }
    }
}
