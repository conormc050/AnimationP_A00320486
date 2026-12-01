using UnityEngine;

public class Mac6AnimationEvents : MonoBehaviour
{
    public AudioClip[] footstepClips;
    public AudioClip landClip;
    [Range(0f, 1f)] public float footstepVolume = 0.5f;
    public float minWeight = 0.2f;
    public float minStepInterval = 0.15f;
    public bool logEvents = true;

    Mac6Controller controller;
    float lastStepTime = -10f;

    void Awake()
    {
        controller = GetComponentInParent<Mac6Controller>();
    }

    public void OnFootstep(AnimationEvent animationEvent)
    {
        if (animationEvent.animatorClipInfo.weight < minWeight)
        {
            return;
        }

        if (Time.time - lastStepTime < minStepInterval)
        {
            return;
        }

        lastStepTime = Time.time;
        Log("OnFootstep " + animationEvent.stringParameter + " from " + animationEvent.animatorClipInfo.clip.name);

        if (footstepClips != null && footstepClips.Length > 0)
        {
            AudioClip clip = footstepClips[Random.Range(0, footstepClips.Length)];
            AudioSource.PlayClipAtPoint(clip, transform.position, footstepVolume);
        }
    }

    public void OnJump()
    {
        Log("OnJump");
    }

    public void OnLand()
    {
        Log("OnLand");
        if (landClip != null)
        {
            AudioSource.PlayClipAtPoint(landClip, transform.position, footstepVolume);
        }
    }

    public void OnPoseWalkStart()
    {
        Log("OnPoseWalkStart");
        if (controller != null)
        {
            controller.SetPoseWalking(true);
        }
    }

    public void OnPoseWalkEnd()
    {
        Log("OnPoseWalkEnd");
        if (controller != null)
        {
            controller.SetPoseWalking(false);
        }
    }

    public void OnPoseHold()
    {
        Log("OnPoseHold");
    }

    public void OnKarateStance(string stage)
    {
        Log("OnKarateStance " + stage);
    }

    void Log(string message)
    {
        if (logEvents)
        {
            Debug.Log("[Mac6 event] " + message);
        }
    }
}
