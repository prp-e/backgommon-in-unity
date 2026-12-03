# Backgammon

A 2D backgammon game with a computer opponent and an optional local two-player mode. It keeps a running score across games until you exit Play mode.

## Play

1. In Unity Hub, add this repository folder as a project and open it with Unity 6.3 (6000.3.18f1).
2. Open **Assets/Backgammon.unity** and press **Play**.
3. Click **Starter roll** to roll one die per side. The lower roll starts and uses both dice for the first turn. Roll again on a tie. Choose **Two players** before the first roll to play locally. Select a highlighted checker, then a highlighted destination. Click **End turn** when the turn is complete.

Ivory moves toward point 1 and Mahogany moves toward point 24. Hit checkers must reenter from the bar first. Click your off tray when it is highlighted. Before rolling, the player who owns the cube can offer a double. Either player can offer when the cube is centered.

## Build for Windows

Open **File > Build Profiles**, choose Windows, and build. The Backgammon scene is already listed in the build settings.

## Artwork

The board, checkers, and die textures were created using built-in image generation. Unity draws the points and pips over the textures and animates the dice, moves, and hits.

- Board: orthographic walnut frame and green felt, with a central hinge.
- Checkers: ivory and dark mahogany discs with turned rings on transparency.
- Die: blank ivory face with rounded corners on transparency.

Rules reference [U.S. Backgammon Federation](https://usbgf.org/backgammon-basics-how-to-play/).
