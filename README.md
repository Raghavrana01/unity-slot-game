# Jackpot: a Unity casino slot machine

A three reel slot machine in a neon night casino, made with Unity 6 (6000.3.31f1) for the Underpin Services game development assignment. It uses the supplied machine, symbols and buttons. It is single player and uses play chips only.

## Game overview

- Pull the lever, or press Space, to spin. Hold Space to keep spinning.
- You start with 1,000 chips. Bet 10, 50 or 100 with the arrow buttons, or bet everything with **ALL IN**.
- You win when all three reels show the same symbol on the middle row.
- After a win you can take the chips, or risk them on **double or nothing**.
- The X button starts a new game. When you run out of chips, the game offers a refill.

| Three of | Pays | Stops per reel (of 16) | Chance per spin |
| --- | --- | --- | --- |
| Seven | bet x 100 | 2 | 0.20% |
| Bar | bet x 15 | 3 | 0.66% |
| Bell | bet x 8, plus 3 free spins | 4 | 1.56% |
| Cherry | bet x 5 | 7 | 8.37% |

About one spin in nine wins. Over many spins the machine pays back 97.2% of what is bet, with every bonus below included.

## Run the WebGL build

Browsers block Unity builds opened directly from a folder, so the build needs a small local web server:

```
cd Build/WebGL
python -m http.server 8000
```

Then open http://localhost:8000.

To open the project instead, add this folder in Unity Hub with editor 6000.3.31f1, open `Assets/Scenes/SlotMachine.unity` and press Play.

## Bonus features

| Feature | How it works | Real odds |
| --- | --- | --- |
| Double or nothing | Risk a win on a coin flip, up to 5 times in a row (32 times the win). The coin turns longer each time. | Exactly 1 in 2, so it adds no advantage for either side |
| ALL IN | Bets every chip on one spin, after a question so it is never a misclick. | The same as any other spin |
| Free spins | Three bells give 3 free spins at double pay. They can win more. | 1.56% per spin |
| Win streak | The second win in a row adds 1 x bet, the third 2 x, the fourth and later 3 x. | Included in the 97.2% |
| On the house | A losing paid spin sometimes gives 1, 2 or 5 x bet. | 1 in 40 losing paid spins |

There are also marquee lights, a coin shower, screen shake and crowd cheers that grow with the size of the win, and a paytable built from the same settings as the payouts, so the two always agree.

## Casino psychology, used openly

Real casinos use these techniques to keep people playing. I wanted the game to feel like a casino without tricking the player, so each one follows a rule.

| Technique | In this game | What keeps it honest |
| --- | --- | --- |
| Suspense | When the first two reels match, the last one slows down over a drum roll. | The result is already decided. Only the animation changes. |
| Near miss | "SO CLOSE!" when the third symbol stops one place away. | It only reacts to results that happen by chance. The reels are never moved to create one. |
| Celebrating wins | Lights, bells and coins for every win. | NET always shows what the whole round really gained or lost. |
| Surprise rewards | On the house chips at random moments. | The odds are written above. |
| Chips, not money | The balance is in chips. | They cannot be bought or cashed out. |
| Streaks | A counter and a growing bonus. | A streak never changes the chance of the next spin. |
| Fast replay | Hold Space to spin again. | It stops whenever there is a choice to make. |

## Approach

**The result is decided before the reels move.** `SlotMachine.Spin()` picks the stops, works out the win and updates the balance. The reels then act out that result. A slow frame or a change to the animation can never change who wins. The coin flip works the same way.

**Rules are separate from Unity.** `Assets/Scripts/Core` is plain C# with no Unity code, so the money logic is tested without running a scene. `GameController` connects it to the views, and each view only shows things and reports clicks.

**Random numbers are fair.** `CryptoRandomSource` uses the system's cryptographic generator, and every one of the 16 stops is equally likely. It also discards the few values that would make low numbers slightly more common. A symbol is common or rare only because of how many stops it has.

**The odds are calculated, then checked.** `SlotRules.ReturnToPlayer()` works out the 97.2% from the rules, and a test plays three million paid spins to confirm it.

**The reel always lands exactly.** `ReelMotion` works out the full distance to the chosen stop first, then covers it by speeding up, running steadily and slowing down. Nothing snaps into place at the end. Reel images and coins are created once and reused.

**Numbers live in one asset.** Bets, payouts, bonuses and the reel strip are in `Assets/Settings/SlotMachineConfig.asset` and can be changed without code.

### Design choices

- I wanted a casino with big risky bets and some chaos, inspired by the pace and mood of *Gamble With Your Friends* and the neon colours of *Cyberpunk 2077*. No art, names, text or sounds come from either game.
- Double or nothing, quick spins with a slow finish, and the psychology features are there because I like that kind of tension in games.
- The asset download had no design document, so the machine layout and lever follow the reference GIF in it.
- The supplied button sheets were cut into one image per state. The skyline, coins, lights and all sounds were generated for this project.
- I directed the design and playtested it, and used Claude as an AI coding assistant.

## Project structure

```
Assets/
  Animations/      Lever pull and winning symbol pulse
  Editor/          Tools that create the prefabs, scene and WebGL build
  Prefabs/         Symbol, reel, coin, paytable row and popups
  Scenes/          SlotMachine.unity
  Scripts/
    Core/          Rules, balance, bonuses, RNG and reel motion (no Unity code)
    Effects/       Coins, lights, screen shake and big words
    Game/          Controller, reels, settings and sound
    UI/            HUD, lever, paytable, popup and double or nothing
  Settings/        Machine settings and the four symbols
  Sounds/
  Tests/           Tests for payouts, risk, fairness and reel motion
  UI/Sprites/      Supplied artwork, and Casino/ made for this project
  WebGLTemplates/  Page that keeps the game 16:9 at any window size
Build/WebGL/       Playable build
```

Run the tests from Window > General > Test Runner > EditMode. The menu Slot Game > Build WebGL makes a new build.
