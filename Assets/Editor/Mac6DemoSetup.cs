using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class Mac6DemoSetup
{
    const string CharacterModel = "Mac6_";
    const string StanceModel = "Mac_Karate_Stance";
    const string ControllerFolder = "Assets/Mac6Demo";
    const string ControllerPath = "Assets/Mac6Demo/Mac6Demo.controller";
    const string StarterAnimations = "Assets/StarterAssets/ThirdPersonController/Character/Animations/";
    const string MaskPath = "Assets/Mac6Demo/UpperBody.mask";
    const string PipelineAssetPath = "Assets/StarterAssets/Environment/RenderPipelineProfiles/StarterAssetsURPAsset.asset";

    [MenuItem("Tools/Mac6/1 Fix Pink Materials", false, 1)]
    public static void FixPinkMaterials()
    {
        RenderPipelineAsset pipeline = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(PipelineAssetPath);
        if (pipeline == null)
        {
            EditorUtility.DisplayDialog("Mac6 Setup", "StarterAssetsURPAsset was not found at " + PipelineAssetPath, "OK");
            return;
        }

        GraphicsSettings.renderPipelineAsset = pipeline;

        int currentLevel = QualitySettings.GetQualityLevel();
        for (int i = 0; i < QualitySettings.names.Length; i++)
        {
            QualitySettings.SetQualityLevel(i, false);
            QualitySettings.renderPipeline = pipeline;
        }
        QualitySettings.SetQualityLevel(currentLevel, false);

        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        int converted = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets/Materials", "Assets/Scenes" }))
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
            if (material != null && material.shader != null && material.shader.name == "Standard")
            {
                ConvertToUrpLit(material, lit);
                converted++;
            }
        }

        AssetDatabase.SaveAssets();
        EditorUtility.DisplayDialog("Mac6 Setup", "URP is now active and " + converted + " Mac6 materials were converted. Use File > Save Project to keep the graphics settings.", "OK");
    }

    static void ConvertToUrpLit(Material material, Shader lit)
    {
        Texture albedo = material.HasProperty("_MainTex") ? material.GetTexture("_MainTex") : null;
        Vector2 scale = material.HasProperty("_MainTex") ? material.GetTextureScale("_MainTex") : Vector2.one;
        Vector2 offset = material.HasProperty("_MainTex") ? material.GetTextureOffset("_MainTex") : Vector2.zero;
        Color color = material.HasProperty("_Color") ? material.GetColor("_Color") : Color.white;
        Texture normal = material.HasProperty("_BumpMap") ? material.GetTexture("_BumpMap") : null;
        float smoothness = material.HasProperty("_Glossiness") ? material.GetFloat("_Glossiness") : 0.5f;
        float metallic = material.HasProperty("_Metallic") ? material.GetFloat("_Metallic") : 0f;

        material.shader = lit;
        material.SetTexture("_BaseMap", albedo);
        material.SetTextureScale("_BaseMap", scale);
        material.SetTextureOffset("_BaseMap", offset);
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Smoothness", smoothness);
        material.SetFloat("_Metallic", metallic);

        if (normal != null)
        {
            material.SetTexture("_BumpMap", normal);
            material.EnableKeyword("_NORMALMAP");
        }

        EditorUtility.SetDirty(material);
    }


    [MenuItem("Tools/Mac6/2 Set Up Demo In Open Scene", false, 2)]
    public static void Setup()
    {
        string modelPath = FindModelPath(CharacterModel);
        if (modelPath == null)
        {
            EditorUtility.DisplayDialog("Mac6 Setup", "Mac6_.fbx was not found in this project.", "OK");
            return;
        }

        AnimationClip walk = FindClip(CharacterModel, "Armature|Walk");
        AnimationClip wave = FindClip(CharacterModel, "Armature|Wave");
        AnimationClip pose = FindClip(CharacterModel, "Armature|Duster_Pose");
        AnimationClip karate = FindClip(StanceModel, "Scene");

        if (walk == null || wave == null || pose == null)
        {
            EditorUtility.DisplayDialog("Mac6 Setup", "Could not find the Walk, Wave or Duster_Pose clips inside Mac6_.fbx.", "OK");
            return;
        }

        if (karate == null)
        {
            EditorUtility.DisplayDialog("Mac6 Setup", "Could not find the Scene clip inside Mac_Karate_Stance.fbx.", "OK");
            return;
        }

        AnimationClip run = FindClipAtPath(StarterAnimations + "Locomotion--Run_N.anim.fbx", "Run_N");
        AnimationClip jumpStart = FindClipAtPath(StarterAnimations + "Jump--Jump.anim.fbx", "JumpStart");
        AnimationClip inAir = FindClipAtPath(StarterAnimations + "Jump--InAir.anim.fbx", "InAir");
        AnimationClip jumpLand = FindClipAtPath(StarterAnimations + "Jump--Jump.anim.fbx", "JumpLand");

        if (run == null || jumpStart == null || inAir == null || jumpLand == null)
        {
            EditorUtility.DisplayDialog("Mac6 Setup", "Could not find the Starter Assets run and jump clips in " + StarterAnimations, "OK");
            return;
        }

        AnimatorController controller = BuildAssets(karate, walk, wave, pose, run, jumpStart, inAir, jumpLand);

        Vector3 spawn = Vector3.up * 0.5f;
        Quaternion spawnRotation = Quaternion.identity;

        GameObject existing = GameObject.Find("Mac6 Player");
        GameObject starterPlayer = GameObject.Find("PlayerArmature");
        if (existing != null)
        {
            spawn = existing.transform.position;
            spawnRotation = Quaternion.Euler(0f, existing.transform.eulerAngles.y, 0f);

            Camera attached = Camera.main;
            if (attached != null && attached.transform.IsChildOf(existing.transform))
            {
                Undo.SetTransformParent(attached.transform, null, "Mac6 Setup");
            }

            Undo.DestroyObjectImmediate(existing);
        }
        else if (starterPlayer != null)
        {
            spawn = starterPlayer.transform.position + Vector3.up * 0.05f;
            spawnRotation = Quaternion.Euler(0f, starterPlayer.transform.eulerAngles.y, 0f);
        }
        else if (SceneView.lastActiveSceneView != null)
        {
            spawn = SceneView.lastActiveSceneView.pivot + Vector3.up * 0.5f;
        }

        DisableObject("PlayerArmature");
        DisableObject("PlayerFollowCamera");

        GameObject player = new GameObject("Mac6 Player");
        Undo.RegisterCreatedObjectUndo(player, "Mac6 Setup");
        player.transform.position = spawn;
        player.transform.rotation = spawnRotation;

        GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(modelPath));
        model.transform.SetParent(player.transform, false);
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;

        Animator animator = model.GetComponentInChildren<Animator>();
        if (animator == null)
        {
            animator = model.AddComponent<Animator>();
        }
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;

        Mac6AnimationEvents events = animator.gameObject.AddComponent<Mac6AnimationEvents>();
        events.footstepClips = LoadFootsteps();
        events.landClip = LoadLand();

        Bounds bounds = GetBounds(model);
        float height = Mathf.Max(bounds.size.y, 0.5f);

        CharacterController body = player.AddComponent<CharacterController>();
        body.height = height;
        body.radius = Mathf.Min(0.35f, height * 0.2f);
        body.center = new Vector3(0f, bounds.min.y - player.transform.position.y + height * 0.5f, 0f);
        body.stepOffset = Mathf.Min(0.4f, height * 0.25f);
        body.slopeLimit = 45f;

        Mac6RagdollBuilder.Build(player, animator);

        Transform pivot = new GameObject("CameraPivot").transform;
        pivot.SetParent(player.transform, false);
        pivot.localPosition = new Vector3(0f, height * 0.85f, 0f);

        Camera cam = Camera.main;
        if (cam == null)
        {
            GameObject camObject = new GameObject("Main Camera");
            camObject.tag = "MainCamera";
            cam = camObject.AddComponent<Camera>();
            camObject.AddComponent<AudioListener>();
        }

        Behaviour brain = cam.GetComponent("CinemachineBrain") as Behaviour;
        if (brain != null)
        {
            Undo.RecordObject(brain, "Mac6 Setup");
            brain.enabled = false;
        }

        Undo.SetTransformParent(cam.transform, pivot, "Mac6 Setup");
        cam.transform.localPosition = new Vector3(0f, height * 0.1f, -height * 1.7f);
        cam.transform.localRotation = Quaternion.identity;

        Mac6Controller movement = player.AddComponent<Mac6Controller>();
        movement.cameraPivot = pivot;

        Selection.activeGameObject = player;
        EditorSceneManager.MarkSceneDirty(player.scene);
    }

    static AudioClip[] LoadFootsteps()
    {
        System.Collections.Generic.List<AudioClip> clips = new System.Collections.Generic.List<AudioClip>();
        foreach (string guid in AssetDatabase.FindAssets("Player_Footstep t:AudioClip"))
        {
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(guid));
            if (clip != null)
            {
                clips.Add(clip);
            }
        }
        return clips.ToArray();
    }

    static AudioClip LoadLand()
    {
        foreach (string guid in AssetDatabase.FindAssets("Player_Land t:AudioClip"))
        {
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(guid));
            if (clip != null)
            {
                return clip;
            }
        }
        return null;
    }

    static AnimationClip FindClipAtPath(string path, string clipName)
    {
        foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
        {
            AnimationClip clip = asset as AnimationClip;
            if (clip != null && clip.name == clipName)
            {
                return clip;
            }
        }
        return null;
    }

    static void DisableObject(string objectName)
    {
        GameObject target = GameObject.Find(objectName);
        if (target != null)
        {
            Undo.RecordObject(target, "Mac6 Setup");
            target.SetActive(false);
        }
    }

    static AnimationEvent Evt(string function, float time, string text = "")
    {
        AnimationEvent animationEvent = new AnimationEvent();
        animationEvent.functionName = function;
        animationEvent.time = time;
        if (text != "")
        {
            animationEvent.stringParameter = text;
        }
        return animationEvent;
    }

    static AnimationClip MakeClip(AnimationClip source, string name, bool loop, AnimationEvent[] events, bool reverse, bool flatten)
    {
        string path = ControllerFolder + "/" + name + ".anim";
        AssetDatabase.DeleteAsset(path);

        AnimationClip clip = new AnimationClip();
        EditorUtility.CopySerialized(source, clip);
        clip.name = name;

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;

        if (reverse)
        {
            ReverseCurves(clip, source.length);
        }

        if (flatten)
        {
            FlattenCurves(clip, 1f / 30f);
            settings.startTime = 0f;
            settings.stopTime = 1f;
        }

        AnimationUtility.SetAnimationClipSettings(clip, settings);
        AssetDatabase.CreateAsset(clip, path);

        if (events != null && events.Length > 0)
        {
            AnimationUtility.SetAnimationEvents(clip, events);
        }

        EditorUtility.SetDirty(clip);
        return clip;
    }

    static void ReverseCurves(AnimationClip clip, float length)
    {
        foreach (EditorCurveBinding binding in AnimationUtility.GetCurveBindings(clip))
        {
            AnimationCurve curve = AnimationUtility.GetEditorCurve(clip, binding);
            Keyframe[] keys = curve.keys;
            Keyframe[] reversed = new Keyframe[keys.Length];
            for (int i = 0; i < keys.Length; i++)
            {
                Keyframe key = keys[keys.Length - 1 - i];
                reversed[i] = new Keyframe(Mathf.Max(0f, length - key.time), key.value, -key.outTangent, -key.inTangent);
            }
            AnimationUtility.SetEditorCurve(clip, binding, new AnimationCurve(reversed));
        }
    }

    static void FlattenCurves(AnimationClip clip, float time)
    {
        foreach (EditorCurveBinding binding in AnimationUtility.GetCurveBindings(clip))
        {
            AnimationCurve curve = AnimationUtility.GetEditorCurve(clip, binding);
            float value = curve.Evaluate(time);
            AnimationCurve flat = new AnimationCurve(new Keyframe(0f, value), new Keyframe(1f, value));
            AnimationUtility.SetEditorCurve(clip, binding, flat);
        }
    }

    static AnimatorController BuildAssets(AnimationClip karateSource, AnimationClip walkSource, AnimationClip waveSource, AnimationClip poseSource, AnimationClip runSource, AnimationClip jumpStartSource, AnimationClip inAirSource, AnimationClip jumpLandSource)
    {
        if (!AssetDatabase.IsValidFolder(ControllerFolder))
        {
            AssetDatabase.CreateFolder("Assets", "Mac6Demo");
        }

        float walkLength = walkSource.length;

        AnimationClip walk = MakeClip(walkSource, "Mac6_Walk", true, new[]
        {
            Evt("OnFootstep", 0.10f, "Left"),
            Evt("OnFootstep", 0.567f, "Right")
        }, false, false);

        AnimationClip walkBack = MakeClip(walkSource, "Mac6_WalkBack", true, new[]
        {
            Evt("OnFootstep", walkLength - 0.567f, "Right"),
            Evt("OnFootstep", walkLength - 0.10f, "Left")
        }, true, false);

        AnimationClip idle = MakeClip(karateSource, "Mac6_Idle", true, null, false, true);

        AnimationClip wave = MakeClip(waveSource, "Mac6_Wave", false, null, false, false);

        AnimationClip pose = MakeClip(poseSource, "Mac6_Pose", false, new[]
        {
            Evt("OnPoseWalkStart", 0.05f),
            Evt("OnPoseWalkEnd", 2.55f),
            Evt("OnPoseHold", 3.2f)
        }, false, false);

        AnimationClip karate = MakeClip(karateSource, "Mac6_Karate", false, new[]
        {
            Evt("OnFootstep", 4.33f, "Left"),
            Evt("OnKarateStance", 4.7f, "Settled"),
            Evt("OnFootstep", 9.5f, "Right")
        }, false, false);

        AnimationClip run = MakeClip(runSource, "Mac6_Run", true, new[]
        {
            Evt("OnFootstep", 0.23f, "Left"),
            Evt("OnFootstep", 0.55f, "Right")
        }, false, false);

        AnimationClip jumpStart = MakeClip(jumpStartSource, "Mac6_JumpStart", false, new[]
        {
            Evt("OnJump", 0.05f)
        }, false, false);

        AnimationClip inAir = MakeClip(inAirSource, "Mac6_InAir", true, null, false, false);

        AnimationClip jumpLand = MakeClip(jumpLandSource, "Mac6_JumpLand", false, new[]
        {
            Evt("OnLand", 0.05f)
        }, false, false);

        return BuildController(idle, walk, walkBack, run, wave, pose, karate, jumpStart, inAir, jumpLand);
    }

    static AnimatorController BuildController(AnimationClip idle, AnimationClip walk, AnimationClip walkBack, AnimationClip run, AnimationClip wave, AnimationClip pose, AnimationClip karate, AnimationClip jumpStart, AnimationClip inAir, AnimationClip jumpLand)
    {
        AssetDatabase.DeleteAsset(ControllerPath);
        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);

        controller.AddParameter("Move", AnimatorControllerParameterType.Float);
        controller.AddParameter("Wave", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Pose", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Karate", AnimatorControllerParameterType.Bool);
        controller.AddParameter("Jump", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Grounded", AnimatorControllerParameterType.Bool);

        BlendTree tree = new BlendTree();
        tree.name = "Locomotion";
        tree.blendType = BlendTreeType.Simple1D;
        tree.blendParameter = "Move";
        tree.useAutomaticThresholds = false;
        tree.AddChild(walkBack, -1f);
        tree.AddChild(idle, 0f);
        tree.AddChild(walk, 1f);
        tree.AddChild(run, 2f);
        AssetDatabase.AddObjectToAsset(tree, controller);

        AnimatorStateMachine machine = controller.layers[0].stateMachine;

        AnimatorState locomotion = machine.AddState("Locomotion");
        locomotion.motion = tree;

        AnimatorState poseState = machine.AddState("Pose");
        poseState.motion = pose;

        AnimatorState karateState = machine.AddState("Karate");
        karateState.motion = karate;

        AnimatorState jumpStartState = machine.AddState("JumpStart");
        jumpStartState.motion = jumpStart;

        AnimatorState inAirState = machine.AddState("InAir");
        inAirState.motion = inAir;

        AnimatorState jumpLandState = machine.AddState("JumpLand");
        jumpLandState.motion = jumpLand;

        machine.defaultState = locomotion;

        AnimatorStateTransition j = Link(locomotion, jumpStartState, false);
        j.duration = 0.05f;
        j.AddCondition(AnimatorConditionMode.If, 0f, "Jump");

        j = Link(locomotion, inAirState, false);
        j.duration = 0.15f;
        j.AddCondition(AnimatorConditionMode.IfNot, 0f, "Grounded");

        j = Link(jumpStartState, inAirState, true);
        j.duration = 0.1f;

        j = Link(inAirState, jumpLandState, false);
        j.duration = 0.05f;
        j.AddCondition(AnimatorConditionMode.If, 0f, "Grounded");

        j = Link(jumpLandState, locomotion, false);
        j.duration = 0.1f;
        j.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Move");

        j = Link(jumpLandState, locomotion, false);
        j.duration = 0.1f;
        j.AddCondition(AnimatorConditionMode.Less, -0.1f, "Move");

        j = Link(jumpLandState, locomotion, true);
        j.exitTime = 0.9f;

        Link(poseState, locomotion, true);

        AnimatorStateTransition t = Link(karateState, locomotion, false);
        t.AddCondition(AnimatorConditionMode.IfNot, 0f, "Karate");

        AnimatorStateTransition toPose = machine.AddAnyStateTransition(poseState);
        toPose.hasExitTime = false;
        toPose.hasFixedDuration = true;
        toPose.duration = 0.2f;
        toPose.canTransitionToSelf = false;
        toPose.AddCondition(AnimatorConditionMode.If, 0f, "Pose");

        AnimatorStateTransition toKarate = machine.AddAnyStateTransition(karateState);
        toKarate.hasExitTime = false;
        toKarate.hasFixedDuration = true;
        toKarate.duration = 0.3f;
        toKarate.canTransitionToSelf = false;
        toKarate.AddCondition(AnimatorConditionMode.If, 0f, "Karate");

        AssetDatabase.DeleteAsset(MaskPath);
        AvatarMask mask = new AvatarMask();
        mask.name = "UpperBody";
        for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++)
        {
            mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i, false);
        }
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.Head, true);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftArm, true);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightArm, true);
        AssetDatabase.CreateAsset(mask, MaskPath);

        controller.AddLayer("UpperBody");
        AnimatorControllerLayer[] layers = controller.layers;
        layers[1].avatarMask = mask;
        layers[1].defaultWeight = 1f;
        layers[1].blendingMode = AnimatorLayerBlendingMode.Override;
        controller.layers = layers;

        AnimatorStateMachine upper = controller.layers[1].stateMachine;
        AnimatorState empty = upper.AddState("Empty");
        AnimatorState waveState = upper.AddState("Wave");
        waveState.motion = wave;
        upper.defaultState = empty;

        Link(waveState, empty, true);

        AnimatorStateTransition toWave = upper.AddAnyStateTransition(waveState);
        toWave.hasExitTime = false;
        toWave.hasFixedDuration = true;
        toWave.duration = 0.2f;
        toWave.canTransitionToSelf = false;
        toWave.AddCondition(AnimatorConditionMode.If, 0f, "Wave");

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        return controller;
    }

    static AnimatorStateTransition Link(AnimatorState from, AnimatorState to, bool useExitTime)
    {
        AnimatorStateTransition transition = from.AddTransition(to);
        transition.hasExitTime = useExitTime;
        transition.exitTime = 1f;
        transition.hasFixedDuration = true;
        transition.duration = 0.2f;
        return transition;
    }

    static string FindModelPath(string modelName)
    {
        foreach (string guid in AssetDatabase.FindAssets(modelName + " t:Model"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (System.IO.Path.GetFileNameWithoutExtension(path) == modelName)
            {
                return path;
            }
        }
        return null;
    }

    static AnimationClip FindClip(string modelName, string clipName)
    {
        string path = FindModelPath(modelName);
        if (path == null)
        {
            return null;
        }

        foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
        {
            AnimationClip clip = asset as AnimationClip;
            if (clip != null && clip.name == clipName)
            {
                return clip;
            }
        }
        return null;
    }

    static Bounds GetBounds(GameObject root)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
        {
            return new Bounds(root.transform.position + Vector3.up * 0.9f, new Vector3(0.6f, 1.8f, 0.6f));
        }

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(renderers[i].bounds);
        }
        return bounds;
    }
}
