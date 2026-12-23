# Jackpot: a Unity slot machine

A three reel slot machine made with Unity 6 (6000.3.31f1) for the Underpin Services game development assignment.

## Game overview

- Pull the lever, or press Space, to spin. You start with 1,000 credits.
- Bet 10, 50 or 100 credits with the arrow buttons.
- You win when all three reels show the same symbol on the middle row.
- The X button starts a new game. When you run out of credits, the game offers a refill.

| Three of | Pays | Stops per reel (of 16) | Chance per spin |
| --- | --- | --- | --- |
| Seven | bet x 100 | 2 | 0.20% |
| Bar | bet x 20 | 3 | 0.66% |
| Bell | bet x 8, plus 3 free spins | 4 | 1.56% |
| Cherry | bet x 5 | 7 | 8.37% |

About one spin in nine wins, and over many spins the machine pays back 95.7% of what is bet.

## Run the WebGL build

Browsers block Unity builds opened directly from a folder, so the build needs a small local web server:

```
cd Build/WebGL
python -m http.server 8000
```

Then open http://localhost:8000.

To open the project instead, add this folder in Unity Hub with editor 6000.3.31f1, open `Assets/Scenes/SlotMachine.unity` and press Play.

## Bonus features

- **Free spins:** three bells give 3 free spins at double pay. They can win more free spins.
- **Suspense:** when the first two reels match, the last one spins longer.
- **Live paytable:** built from the same settings as the payouts, so the two always agree.
- Win pulse, counting win total, lever animation and sound effects.

## Approach

**The result is decided before the reels move.** `SlotMachine.Spin()` picks the stops, works out the win and updates the balance. The reels then act out that result. A slow frame or a change to the animation can never change who wins.

**Rules are separate from Unity.** `Assets/Scripts/Core` is plain C# with no Unity code, so the money logic is tested without running a scene. `GameController` connects it to the views, and each view only shows things and reports clicks.

**Random numbers are fair.** `CryptoRandomSource` uses the system's cryptographic generator, and every one of the 16 stops is equally likely. It also discards the few values that would make low numbers slightly more common. A symbol is common or rare only because of how many stops it has.

**The reel always lands exactly.** `ReelMotion` works out the full distance to the chosen stop first, then covers it by speeding up, running steadily and slowing down. Nothing snaps into place at the end. Each reel reuses five images, so no objects are created during a spin.

**Numbers live in one asset.** Bets, payouts, free spins and the reel strip are in `Assets/Settings/SlotMachineConfig.asset` and can be changed without code.

### Assumptions

- The asset download had no design document, so the layout, bets and lever follow the reference GIF in it.
- The supplied button sheets were cut into one image per state. The sounds were generated for this project.

## Project structure

```
Assets/
  Animations/   Lever pull and winning symbol pulse
  Editor/       Tools that create the prefabs, scene and WebGL build
  Prefabs/      Symbol, reel, paytable row and popup
  Scenes/       SlotMachine.unity
  Scripts/
    Core/       Rules, balance, RNG and reel motion (no Unity code)
    Game/       Controller, reels, settings and sound
    UI/         HUD, lever, paytable and popup
  Settings/     Machine settings and the four symbols
  Sounds/
  Tests/        Tests for payouts, fairness and reel motion
  UI/Sprites/   Supplied artwork
Build/WebGL/    Playable build
```

Run the tests from Window > General > Test Runner > EditMode. The menu Slot Game > Build WebGL makes a new build.
