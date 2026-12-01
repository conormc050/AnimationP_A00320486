using System.Collections.Generic;
using UnityEngine;

public static class Mac6RagdollBuilder
{
    const float FlexSign = 1f;

    public static Mac6Ragdoll Build(GameObject player, Animator animator)
    {
        Transform hips = animator.GetBoneTransform(HumanBodyBones.Hips);
        Transform spine = animator.GetBoneTransform(HumanBodyBones.Spine);
        Transform neck = animator.GetBoneTransform(HumanBodyBones.Neck);
        Transform head = animator.GetBoneTransform(HumanBodyBones.Head);
        Transform legL = animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
        Transform kneeL = animator.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
        Transform footL = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
        Transform legR = animator.GetBoneTransform(HumanBodyBones.RightUpperLeg);
        Transform kneeR = animator.GetBoneTransform(HumanBodyBones.RightLowerLeg);
        Transform footR = animator.GetBoneTransform(HumanBodyBones.RightFoot);
        Transform armL = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
        Transform elbowL = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
        Transform handL = animator.GetBoneTransform(HumanBodyBones.LeftHand);
        Transform armR = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
        Transform elbowR = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
        Transform handR = animator.GetBoneTransform(HumanBodyBones.RightHand);

        if (neck == null)
        {
            neck = head;
        }

        Transform[] required = { hips, spine, head, legL, kneeL, footL, legR, kneeR, footR, armL, elbowL, handL, armR, elbowR, handR };
        foreach (Transform bone in required)
        {
            if (bone == null)
            {
                Debug.LogError("Mac6 ragdoll: a required humanoid bone is missing, so no ragdoll was built.");
                return null;
            }
        }

        Transform root = animator.transform;
        Vector3 right = root.right;
        Vector3 forward = root.forward;

        List<Rigidbody> bodies = new List<Rigidbody>();
        bodies.Add(AddBody(hips, 4f));
        bodies.Add(AddBody(spine, 5f));
        bodies.Add(AddBody(head, 1.5f));
        bodies.Add(AddBody(legL, 3.5f));
        bodies.Add(AddBody(kneeL, 2.2f));
        bodies.Add(AddBody(legR, 3.5f));
        bodies.Add(AddBody(kneeR, 2.2f));
        bodies.Add(AddBody(armL, 1.2f));
        bodies.Add(AddBody(elbowL, 0.8f));
        bodies.Add(AddBody(armR, 1.2f));
        bodies.Add(AddBody(elbowR, 0.8f));

        float shoulderWidth = Vector3.Distance(armL.position, armR.position);
        float torsoHeight = Vector3.Distance(hips.position, head.position);

        AddHipsCollider(hips, legL, legR);
        AddLimbCollider(spine, neck, shoulderWidth * 0.28f);
        AddHeadCollider(head, torsoHeight * 0.17f, root.up);
        AddLimbCollider(legL, kneeL, 0.2f, true);
        AddLimbCollider(kneeL, footL, 0.16f, true);
        AddLimbCollider(legR, kneeR, 0.2f, true);
        AddLimbCollider(kneeR, footR, 0.16f, true);
        AddLimbCollider(armL, elbowL, 0.17f, true);
        AddLimbCollider(elbowL, handL, 0.15f, true);
        AddLimbCollider(armR, elbowR, 0.17f, true);
        AddLimbCollider(elbowR, handR, 0.15f, true);

        AddJoint(spine, right, forward, -20f, 20f, 10f);
        AddJoint(head, right, forward, -40f, 25f, 25f);

        AddJoint(legL, right, Swing(right, legL, kneeL), -20f, 70f, 30f);
        AddJoint(legR, right, Swing(right, legR, kneeR), -20f, 70f, 30f);
        AddJoint(kneeL, Hinge(kneeL, footL, -forward), Swing(Hinge(kneeL, footL, -forward), kneeL, footL), -80f, 0f, 0f);
        AddJoint(kneeR, Hinge(kneeR, footR, -forward), Swing(Hinge(kneeR, footR, -forward), kneeR, footR), -80f, 0f, 0f);

        AddJoint(armL, Hinge(armL, elbowL, forward), Swing(Hinge(armL, elbowL, forward), armL, elbowL), -80f, 40f, 50f);
        AddJoint(armR, Hinge(armR, elbowR, forward), Swing(Hinge(armR, elbowR, forward), armR, elbowR), -80f, 40f, 50f);
        AddJoint(elbowL, Hinge(elbowL, handL, forward), Swing(Hinge(elbowL, handL, forward), elbowL, handL), -120f, 0f, 0f);
        AddJoint(elbowR, Hinge(elbowR, handR, forward), Swing(Hinge(elbowR, handR, forward), elbowR, handR), -120f, 0f, 0f);

        Mac6Ragdoll ragdoll = player.AddComponent<Mac6Ragdoll>();
        ragdoll.animator = animator;
        ragdoll.hips = hips;
        ragdoll.bodies = bodies.ToArray();
        return ragdoll;
    }

    static Rigidbody AddBody(Transform bone, float mass)
    {
        Rigidbody body = bone.gameObject.AddComponent<Rigidbody>();
        body.mass = mass;
        body.drag = 0.1f;
        body.angularDrag = 0.5f;
        body.isKinematic = true;
        return body;
    }

    static int DominantAxis(Vector3 v)
    {
        float x = Mathf.Abs(v.x);
        float y = Mathf.Abs(v.y);
        float z = Mathf.Abs(v.z);
        if (x >= y && x >= z)
        {
            return 0;
        }
        return y >= z ? 1 : 2;
    }

    static float PerpendicularScale(Transform bone, int axis)
    {
        Vector3 s = bone.lossyScale;
        float a = Mathf.Abs(s[(axis + 1) % 3]);
        float b = Mathf.Abs(s[(axis + 2) % 3]);
        return Mathf.Max(Mathf.Max(a, b), 0.0001f);
    }

    static void AddLimbCollider(Transform bone, Transform child, float radius, bool radiusIsFactor = false)
    {
        Vector3 local = bone.InverseTransformPoint(child.position);
        int axis = DominantAxis(local);
        float worldLength = Vector3.Distance(bone.position, child.position);
        float worldRadius = radiusIsFactor ? worldLength * radius : radius;

        CapsuleCollider capsule = bone.gameObject.AddComponent<CapsuleCollider>();
        capsule.direction = axis;
        capsule.center = local * 0.5f;
        capsule.radius = worldRadius / PerpendicularScale(bone, axis);
        capsule.height = Mathf.Max(Mathf.Abs(local[axis]), capsule.radius * 2.01f);
        capsule.enabled = false;
    }

    static void AddHipsCollider(Transform hips, Transform legL, Transform legR)
    {
        Vector3 l = hips.InverseTransformPoint(legL.position);
        Vector3 r = hips.InverseTransformPoint(legR.position);
        Vector3 span = r - l;
        int axis = DominantAxis(span);
        float worldWidth = Vector3.Distance(legL.position, legR.position);

        CapsuleCollider capsule = hips.gameObject.AddComponent<CapsuleCollider>();
        capsule.direction = axis;
        capsule.center = (l + r) * 0.5f;
        capsule.radius = worldWidth * 0.4f / PerpendicularScale(hips, axis);
        capsule.height = Mathf.Abs(span[axis]) + capsule.radius * 1.2f;
        capsule.enabled = false;
    }

    static void AddHeadCollider(Transform head, float worldRadius, Vector3 up)
    {
        SphereCollider sphere = head.gameObject.AddComponent<SphereCollider>();
        float scale = Mathf.Max(Mathf.Abs(head.lossyScale.x), Mathf.Max(Mathf.Abs(head.lossyScale.y), Mathf.Abs(head.lossyScale.z)));
        sphere.radius = worldRadius / Mathf.Max(scale, 0.0001f);
        sphere.center = head.InverseTransformPoint(head.position + up * worldRadius * 0.8f);
        sphere.enabled = false;
    }

    static Vector3 Hinge(Transform bone, Transform child, Vector3 flexTowards)
    {
        Vector3 along = (child.position - bone.position).normalized;
        Vector3 axis = Vector3.Cross(along, flexTowards);
        if (axis.sqrMagnitude < 0.000001f)
        {
            axis = Vector3.right;
        }
        return axis.normalized * FlexSign;
    }

    static Vector3 Swing(Vector3 twist, Transform bone, Transform child)
    {
        Vector3 along = (child.position - bone.position).normalized;
        Vector3 swing = Vector3.Cross(twist, along);
        if (swing.sqrMagnitude < 0.000001f)
        {
            swing = Vector3.up;
        }
        return swing.normalized;
    }

    static Rigidbody FindConnected(Transform bone)
    {
        Transform parent = bone.parent;
        while (parent != null)
        {
            Rigidbody body = parent.GetComponent<Rigidbody>();
            if (body != null)
            {
                return body;
            }
            parent = parent.parent;
        }
        return null;
    }

    static void AddJoint(Transform bone, Vector3 twistWorld, Vector3 swingWorld, float low, float high, float swing)
    {
        CharacterJoint joint = bone.gameObject.AddComponent<CharacterJoint>();
        joint.connectedBody = FindConnected(bone);
        joint.anchor = Vector3.zero;
        joint.axis = bone.InverseTransformDirection(twistWorld).normalized;
        joint.swingAxis = bone.InverseTransformDirection(swingWorld).normalized;
        joint.enableProjection = true;
        joint.enablePreprocessing = false;

        SoftJointLimit lowLimit = new SoftJointLimit();
        lowLimit.limit = low;
        joint.lowTwistLimit = lowLimit;

        SoftJointLimit highLimit = new SoftJointLimit();
        highLimit.limit = high;
        joint.highTwistLimit = highLimit;

        SoftJointLimit swing1 = new SoftJointLimit();
        swing1.limit = swing;
        joint.swing1Limit = swing1;

        SoftJointLimit swing2 = new SoftJointLimit();
        swing2.limit = 0f;
        joint.swing2Limit = swing2;
    }
}
