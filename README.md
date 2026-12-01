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

## Work completed

- Created Mac(from its always sunny) character and its Walk, Wave, Duster Pose and karate stance animations in Blender.
- Brought the character into the Starter Assets Playground scene with a third-person camera and keyboard and mouse controls.
- Made the Duster pose move the character forward while it walks, added the karate toggle and a walk-back.
- Built an animation state machine, a locomotion blend tree, animation events and a ragdoll
- Added run and jump animations from Starter Assets.

## Animation state machine

The base layer switches between locomotion, the Duster pose, karate and the jump sequence (start, in air, land). A second layer, limited to the head and arms by an avatar mask, plays the wave so Mac6 can wave while walking.

![Base layer](docs/02-state-machine-base.png)

![Upper body layer](docs/03-state-machine-upperbody.png)

## Blend tree

Inside the locomotion state, one value called Move blends between walking backwards, idle, walking and running, so the character eases between speeds instead of snapping.

![Blend tree](docs/04-blend-tree.png)

## Meta channels

Events are markers placed on the animation clips. When playback reaches one, it calls a function in the script. They the footstep sounds, the jump and landing, and then start and stop the forward movement in the Duster pose Anim.

![Walk clip in the Animation window](docs/05-animation-window-walk.png)

![Events printing in the Console](docs/06-console-events.png)

## Ragdoll

Each main bone has a physics body and joint that stay switched off while the animations plays. Pressing X turns the animation off and applies physics. Pressing X again stands the character up where it landed(roughly) and blends the pose back into the animation.

![Ragdoll](docs/07-ragdoll.png)

## Credits

- Mac6 and the karate stance: made in Blender.
- Starter Assets, First Person and Third Person Character Controllers (Unity Technologies, Asset Store): the Playground scene, the run and jump animations and the footstep sounds. Not my work, and used under the Asset Store licence.

## Reflection

The biggest takeaway from this project as a total is that the four elements blend together as one to provide a fluid character controller, state machines decide what animation is working and in control over the rest. The blend tree handles the changes in that control from walk to run to jump constantly working, the animation events or meta channels tie the code down to the exact moment inside a clip, and then the rag doll changes control to physics and then back again to give a realistic view of a persons movements.

Animation events are where i got to use my creativity the most. The Duster pose first moved the character forward on a timer. Moving that onto events placed on the clip meant the movement started and stopped with the animation itself taking control from the player and given to the animator entirely for a moment. I also found that events fire from every clip in a blend, so footsteps needed checks to avoid doubled or constant horrific sounds.

The ragdoll was the hardest part. The joints need the right directions and limits or the knees and elbows bend the wrong way and look like something you cant just press x to stand up from, and getting back up is only a simple blend from the lying pose to standing, so it looks basic rather than realistic as i lacked time to detail it.

Other problems were practical. The scene was pink because no render pipeline was assigned, and some of my scripts reverted in the project and had to be applied again aswell as a lot of difficulties with using blender for the first time and makehuman as a whole was trouble.

If I did this again I would add a proper get-up animation, tune the run speed to stop the feet sliding, and add an on-screen readout of the current state and last event and some extra fine tuning in the model itself and some scripts.

AI assistance: I used Claude to help write the scripts and to explain the Unity concepts, and I checked and tested the result in the editor.
