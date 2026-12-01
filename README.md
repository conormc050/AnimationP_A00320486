# Mac6 Animation Demo

A Unity demo that shows a custom Blender character, Mac6, and its animations in the Starter Assets Playground scene. It was built for the module element covering animation state machines, blend trees, meta channels (animation events) and animated-to-ragdoll transitions.

Unity 2021.3.37f1, URP 12.1.14, Input System 1.7.0, Cinemachine 2.8.9.

## Running it

1. Open the project in Unity 2021.3 and let it compile.
2. Open `Assets/StarterAssets/ThirdPersonController/Scenes/Playground`.
3. If the scene is pink, run `Tools > Mac6 > 1 Fix Pink Materials`.
4. Run `Tools > Mac6 > 2 Set Up Demo In Open Scene`. This builds the clip copies with events, the animator controller, the ragdoll and the Mac6 Player.
5. Press Play and click in the Game view.

## Controls

| Input | Result |
| --- | --- |
| W A S D | Move (S plays the reversed walk) |
| Shift | Run |
| Space | Jump |
| E | Wave (upper body only, works while walking) |
| Q | Duster pose, walks forward during the walking part |
| R | Karate stance on or off |
| B | Walk back the distance of the last Duster pose |
| X | Ragdoll on, press again to get back up |
| Esc | Release or recapture the cursor |

## What is in it

- **Animation state machine** (`Assets/Mac6Demo/Mac6Demo.controller`): Locomotion, Pose, Karate, JumpStart, InAir and JumpLand on the base layer, and an UpperBody layer with an avatar mask for the wave.
- **Blend tree**: a 1D tree inside Locomotion driven by one float, `Move`. Reversed walk at -1, idle at 0, walk at 1, run at 2.
- **Meta channels** (`Mac6AnimationEvents.cs`): animation events on copies of each clip. Footsteps at the foot plants, jump and land events, and `OnPoseWalkStart` and `OnPoseWalkEnd`, which switch the Duster pose's forward movement on and off. The events print to the Console.
- **Ragdoll** (`Mac6RagdollBuilder.cs`, `Mac6Ragdoll.cs`): a rigidbody, collider and character joint on each major bone, switched off while animated. X disables the Animator and Character Controller and hands the bones to physics. Pressing X again places the character where the hips landed and blends the physics pose back into the animation over half a second.

## Credits

- Mac6 and the karate stance: made in Blender by me.
- Starter Assets, First Person and Third Person Character Controllers (Unity Technologies, Asset Store): the Playground scene, the run and jump animations and the footstep sounds. Not my work, and used under the Asset Store licence.

## Reflection

[Edit this section in your own words before you submit.]

The main thing I learned is that the four elements work as one system rather than four separate features. The state machine decides which animation is in control, the blend tree handles the movement between idle, walk and run, the animation events tie code to exact moments in a clip, and the ragdoll is a deliberate hand-off from the animation system to physics and back.

Animation events were the most useful idea. The Duster pose originally moved the character forward on a timer. Moving that onto events placed on the clip meant the movement started and stopped with the animation itself, and I only had to measure the timings from the clip once. I also found that events fire from every clip in a blend, so footsteps needed a weight check and a minimum interval to avoid doubled or phantom sounds.

The ragdoll was the hardest part. A Unity ragdoll needs the right joint axes and limits, and the knees and elbows can bend the wrong way if the axis sign is wrong. I built it from a script instead of the Ragdoll Wizard so it could be rebuilt every time, and added a `FlexSign` setting for exactly that case. Getting back up is a blend between the lying pose and the standing animation, so it is simple rather than realistic.

Other problems were practical. The Starter Assets scene was pink because no URP pipeline asset was assigned, and some of my scripts reverted in the project and had to be re-applied. The run and jump clips come from Starter Assets and were retargeted onto Mac6 because both use the Humanoid rig type.

If I did this again I would add a proper get-up animation chosen by whether the character lands face up or face down, tune the run speed to remove foot sliding, and add a small on-screen readout of the current state and last event.

**AI assistance:** [Edit as needed.] I used Claude to help write the setup, controller, event and ragdoll scripts and to explain the Unity concepts, and I reviewed and tested the result in the editor.
