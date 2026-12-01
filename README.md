# Mac6 Animation Demo

A Unity demo that shows my custom Blender character, Mac6, and its animations in the Starter Assets Playground scene. It covers animation state machines, blend trees, meta channels (animation events) and an animated-to-ragdoll transition.

![Mac6 in the Playground scene](docs/01-playground-mac6.png)

## Demo video

[![Click to watch the demo](docs/demo-thumb.jpg)](docs/demo.mp4)

The clip shows walking, running, jumping, the Duster pose, karate, and the ragdoll switching on and recovering, with the Console showing the animation events as they fire.

## Running it

1. Open the project in Unity and let it compile.
2. Open the Playground scene in `Assets/StarterAssets/ThirdPersonController/Scenes`.
3. If the scene is pink, run `Tools > Mac6 > 1 Fix Pink Materials`.
4. Run `Tools > Mac6 > 2 Set Up Demo In Open Scene`.
5. Press Play and click in the Game view.

## Controls

| Input | Result |
| --- | --- |
| W A S D | Move |
| Shift | Run |
| Space | Jump |
| E | Wave |
| Q | Duster pose |
| R | Karate stance on or off |
| B | Walk back after the Duster pose |
| X | Ragdoll on, press again to get back up |
| Esc | Release the cursor |

## Work completed

- Created the Mac6 character and its Walk, Wave, Duster Pose and karate stance animations in Blender.
- Brought the character into the Starter Assets Playground scene with a third-person camera and keyboard and mouse controls.
- Fixed the pink materials by switching the project to the Universal Render Pipeline and converting the materials.
- Made the Duster pose move the character forward while it walks, added the karate toggle and a walk-back.
- Built an animation state machine, a locomotion blend tree, animation events and a ragdoll, described below.
- Added run and jump animations from Starter Assets, retargeted onto Mac6.

## Animation state machine

The base layer switches between locomotion, the Duster pose, karate and the jump sequence (start, in air, land). A second layer, limited to the head and arms by an avatar mask, plays the wave so Mac6 can wave while walking.

![Base layer](docs/02-state-machine-base.png)

![Upper body layer](docs/03-state-machine-upperbody.png)

## Blend tree

Inside the locomotion state, one value called Move blends between walking backwards, idle, walking and running, so the character eases between speeds instead of snapping.

![Blend tree](docs/04-blend-tree.png)

## Meta channels (animation events)

Events are markers placed on the animation clips. When playback reaches one, it calls a function in a script. They drive the footstep sounds, the jump and landing, and they start and stop the forward movement in the Duster pose.

![Walk clip in the Animation window](docs/05-animation-window-walk.png)

![Events printing in the Console](docs/06-console-events.png)

## Ragdoll

Each main bone has a physics body and joint that stay switched off while the character animates. Pressing X turns the animation off and lets physics take over. Pressing X again stands the character up where it landed and blends the pose back into the animation.

![Ragdoll](docs/07-ragdoll.png)

## Credits

- Mac6 and the karate stance: made in Blender.
- Starter Assets, First Person and Third Person Character Controllers (Unity Technologies, Asset Store): the Playground scene, the run and jump animations and the footstep sounds. Not my work, and used under the Asset Store licence.

## Reflection

The main thing I learned is that these four elements work together as one system. The state machine decides which animation is in control, the blend tree handles the movement between idle, walk and run, the animation events tie code to exact moments in a clip, and the ragdoll hands the character over to physics and back.

Animation events were the most useful idea. The Duster pose first moved the character forward on a timer. Moving that onto events placed on the clip meant the movement started and stopped with the animation itself. I also found that events fire from every clip in a blend, so footsteps needed checks to avoid doubled or phantom sounds.

The ragdoll was the hardest part. The joints need the right directions and limits or the knees and elbows bend the wrong way, and getting back up is only a simple blend from the lying pose to standing, so it looks basic rather than realistic.

Other problems were practical. The scene was pink because no render pipeline was assigned, and some of my scripts reverted in the project and had to be applied again.

If I did this again I would add a proper get-up animation, tune the run speed to stop the feet sliding, and add an on-screen readout of the current state and last event.

AI assistance: I used Claude to help write the scripts and to explain the Unity concepts, and I checked and tested the result in the editor.
