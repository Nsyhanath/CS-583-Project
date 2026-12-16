# Strike Zone

**Group Members:**
* Nathan Syhanath
* Jonathan Hoang
* Perfect Phanitchaleun
* Charles Kim
* Nico ReyasBautista
---

**Game Description:** 
<p>
Strike Zone is a game that puts a twist on bowling. Although there exists bowling games such as WII Sports and the Official PBA Bowling game, Strike Zone delivers a powerful strike that combines similar game physics and gameplay that both games do well at performing, there will be nothing left to spare.
</p>

---

**Demo Video**
[![Watch the Strike Zone demo on YouTube](https://img.youtube.com/vi/Stta99YPXJc/hqdefault.jpg)](https://youtu.be/Stta99YPXJc)

▶ **[Watch the demo video on YouTube](https://youtu.be/Stta99YPXJc)**

---
 
**Getting Started:**
* Open the project with **Unity 6000.6.2f1**. Older versions (like 6000.2) show a "Project has invalid dependencies" error and none of the scripts will load. In Unity Hub, click the version next to the project and pick 6000.6.2f1.
* Open `Assets/Scenes/TitleScreen.unity` and press **Play**, or open `Assets/Scenes/BowlingAlley.unity` to go straight to the lane.
* To set up or rebuild the scenes, click **Strike Zone** in Unity's top menu bar and choose **Build Title Screen Scene** or **Build Bowling Alley Scene**. If Unity asks to import **TMP Essential Resources**, click **Import**, then run the menu item again.
* Rebuilding replaces the scene from scratch, so anything added to it by hand is lost, including the **Placement Bar** and **Power Bar** under HUD. Commit your work before rebuilding, and only rebuild if the scene is missing or broken.

---


**How to Play (Bowling Alley):**
1. **Placement:** A marker slides across the bar at the bottom of the screen and the ball slides along the foul line with it. Press **Space** to lock where the ball starts. Green is the center of the lane, then orange, then red on the outside.
2. **Shot setup:** Pick a target arrow, rotation (how much it hooks) and tilt (how long it skids first). Use the hand button (or **H**) to bowl right or left handed. **Up / Down** picks a row, **Left / Right** changes it, **Space** confirms. A bar at the lower left then fills and empties; press **Space** again to throw. The higher it is, the faster the ball goes.
3. **While rolling:** Hold **A** or **D** to steer the ball a little before it reaches the arrows.
4. **Scoring:** The TV to the right of the lane shows all 10 frames, the current score, and the best completed game on this device. Press **I** to inspect the TV and **I** again to return to the lane. The game ends after 10 frames, including any bonus balls earned in the tenth. Press **R** at game over to play again.
5. **Camera:** Press **V** to switch between Bowler POV (behind the ball), Audience POV (a raised seat that pans and zooms with the ball) and Ball POV (riding on the ball). The choice is remembered. A strike gets a slow orbit around the pin deck.
6. **Celebrations:** Spares, strikes, doubles, turkeys, longer streaks, a perfect game and a new high score each get their own celebration, with dancing pins. Press **Space** or **Enter** to skip one.
7. **Sound:** Press **M** to mute or unmute. Sound effects are synthesized placeholders until real clips are added. To add music or replace an effect, drag clips into **Assets/StrikeZone/Resources/StrikeZoneSounds** (see `Assets/StrikeZone/Audio/Music/README.md`).
8. **Other lanes:** The four lanes either side have their own games going, each with a different simulated bowler and a live score above the pins. They are animation only and can't affect your lane.
 
Other keys: **1 / 2 / 3** switch between the 8, 12 and 16 lb balls, and **Esc** goes back to the title screen. Heavier balls hit harder, and both meters move faster with them.
 
---


**Goals for the Game:**
* Add a line that correlates to where the ball will be released from the foul line up to the target arrows.
* Create a power/hook meter that shows the bowler how much the ball will spin, the speed at which it will go, and how much tilt the ball will have.
* Adding a visual graphic that shows what pins remain, so the bowler knows how to adjust their positioning and ball motion.
* Add a scoreboard that shows the current and previous frame.
    * *Optional Goals:*
        * Add obstacles that bowlers can dodge.
        * Add oil patterns that actually gets worn down as you throw the ball (Bowling Balls can pick up/move the oil to the side, which causes dry spots and drags oil down to areas that doesn't have oil).
        * Add a visual bowler throwing the bowling ball.
---

**Goals/Responsibility per Group Member:**
* Nathan Syhanath: Work on fine tuning the UI for the menu and the HUD in game, adding any additional information the bowler could use to their advantage.
* Jonathan Hoang: Continue to touch up on art designs of the lanes, create multiple bowling balls, and how the bowling ball and bowling pins react to each other. Created the throw meter functions, including the placement meter and the power meter, along with their gradient bars and the power bar that follows the ball.
* Perfect Phanitchaleun: Create the music that plays in the menu as well as when the bowler strikes/spares/gutters.
* Charles Kim: Provide quality assurance that bowling game replicates real life bowling and work on the physics/reaction of the bowling ball.
* Nico ReyasBautista: Assist with UI/HUD and art design to reduce workload of the other members.
