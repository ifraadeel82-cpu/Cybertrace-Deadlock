# Chapter 3 setup and test: The Network Ghost

## A. Downloads (free, mixamo.com)
1. **Fight animations**: Format **FBX for Unity**, Skin **Without Skin**. Tick **In Place** if the option shows. Rename the files and put them in `Assets/Animations/Mixamo/`:
   - "Fight Idle" as `FightIdle.fbx`
   - "Cross Punch" as `Punch.fbx`
   - "Body Block" as `Block.fbx`
   - "Dodging" as `Dodge.fbx`
   - "Head Hit" as `HitReaction.fbx`
   - "Knocked Out" as `KnockedOut.fbx`
2. **Attacker**: the Mixamo character **SWAT**. Download it as FBX for Unity, **With Skin**, T-pose. Put it in `Assets/Art/Characters/Attacker/`. Do NOT put it in the Mixamo animations folder.
3. Sounds: none needed. The alarm, punches and whoosh are generated in code.

## B. Build
1. In Headquarters, select Alex's `.fbx` and run **CYBERTRACE > Characters > 2. Set Up Alex** again so Alex gets the fight animations. The ServerRoom scene picks Alex up automatically.
2. **CYBERTRACE > Build Server Room (Chapter 3)**. This makes `Assets/Scenes/Levels/ServerRoom.unity` and adds it to Build Settings.
3. Select the SWAT `.fbx`, then **CYBERTRACE > Characters > 7. Set Up Attacker**.
4. **Install Environment Assets** (textures, sky, sounds in this scene too), save (Ctrl+S), then **Generate Lighting**.
5. In **Headquarters**, run **Add Chapter 2 Rooms To Open Headquarters** once more. This makes the end of Chapter 2 load the ServerRoom.

## C. Test (open ServerRoom and press Play)
Pressing Play in ServerRoom starts Chapter 3 directly, with the evidence from Chapters 1 and 2.
- [ ] "CHAPTER 3 / THE NETWORK GHOST", then Alex's intro lines
- [ ] Network monitor (left): **E07** network logs. Access terminal (right): access records, unknown devices, deleted logs
- [ ] Main console (far end): **Recover deleted file**. Lights flicker, the alarm sounds, the door behind you shuts
- [ ] The camera goes to third person. The attacker comes through the maintenance door and says his lines
- [ ] Fight: **Left mouse** punch, **hold right mouse** block, **Q** dodge (+ WASD for direction). When "INCOMING" shows, block or dodge
- [ ] Lose on purpose once: "YOU WERE OVERPOWERED", and the fight restarts
- [ ] Win: back to first person. Pick up the **access card (E08)** and listen to the **damaged device**
- [ ] The emergency exit opens (green sign). Walk through it, and "CHAPTER 3 COMPLETE" shows
- [ ] No red errors in the Console
