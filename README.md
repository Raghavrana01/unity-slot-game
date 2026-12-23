# Jackpot: a Unity casino slot machine

A three reel slot machine in a neon night casino, made with Unity 6 (6000.3.31f1) for the Underpin Services game development assignment. The machine and the four symbols are 3D versions of the supplied artwork, and the supplied buttons and popup are used as they came. **Settings (the gear button) switches to the supplied artwork, untouched.** It is single player and uses play chips only.

| Night Casino 3D | Underpin Original, and the comeback game |
| --- | --- |
| ![The 3D casino machine](Docs/night-casino.jpg) | ![The supplied machine and symbols](Docs/underpin-original.jpg) |
| ![A mega win](Docs/mega-win.jpg) | ![Follow the Ace](Docs/follow-the-ace.jpg) |

## Game overview

- Pull the lever, press SPIN or press Space. Hold Space to keep spinning.
- You start with 1,000 chips. Bet 10, 50 or 100 with the arrow buttons, or bet everything with **ALL IN**.
- You win when all three reels show the same symbol on the middle row.
- After a win you can take the chips, or risk them on **double or nothing**.
- When you run out of chips, win a new stack of 1,000 by playing **Follow the Ace**.
- The slider sets the volume, the speaker turns the sound off, and the X button starts a new game.
- The gear opens Settings, where you choose the graphics: **Night Casino 3D** or **Underpin Original**. The game remembers your choice.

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
| Follow the Ace | Out of chips? Three cards are shuffled face down. Find the ace in three rounds, each with more and faster swaps, to win 1,000 chips back. A wrong card only repeats the round. | No luck at all: watch closely and you always find it |
| On the house | A losing paid spin sometimes gives 1, 2 or 5 x bet. | 1 in 40 losing paid spins |

There are also running lights, turning light rays, a coin shower and screen shake that grow with the size of the win, and a paytable built from the same settings as the payouts, so the two always agree.

## Casino psychology, used openly

Real casinos use these techniques to keep people playing. I wanted the game to feel like a casino without tricking the player, so each one follows a rule.

| Technique | In this game | What keeps it honest |
| --- | --- | --- |
| Suspense | When the first two reels match, the last one slows down over a heartbeat. | The result is already decided. Only the animation changes. |
| Near miss | "SO CLOSE!" when the third symbol stops one place away. | It only reacts to results that happen by chance. The reels are never moved to create one. |
| Celebrating wins | Lights, coins and music for every win. | NET always shows what the whole round really gained or lost. |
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

**Follow the Ace is honest too.** `AceShuffle` makes the list of swaps and moves the ace with them, and the screen acts out exactly that list. A test follows every swap in 500 games and finds the ace every time.

**The reels are flat pictures that look round.** Each symbol's place on the reel becomes an angle on a drum, which gives its height and how flat it looks. Above a certain speed the symbols change to blurred copies.

**Two sets of art, one game.** Settings changes the machine, symbols, lever and background. Shared parts such as the buttons move to fit each machine. The rules, odds and sounds never change, and `ArtSwitcher` does not touch the game logic.

**Numbers live in one asset.** Bets, payouts, bonuses and the reel strip are in `Assets/Settings/SlotMachineConfig.asset` and can be changed without code.

### Design choices

- I wanted a casino with big risky bets and some chaos, inspired by the pace and mood of *Gamble With Your Friends* and the neon colours of *Cyberpunk 2077*. No art, names, text or sounds come from either game.
- Double or nothing, quick spins with a slow finish, and the psychology features are there because I like that kind of tension in games.
- Going broke used to be a dead end with a refill button. I wanted a challenge there, so the player earns the chips back with skill.
- After playing version 2 I asked for richer graphics, a clearer font, gentler sounds and slightly slower reels. Version 3 is the result.
- The supplied symbols are 96 pixel images. They were rebuilt in Blender from their own outlines and colours so they stay sharp on a large screen. The originals can be played too: I added the switch in Settings so the supplied art can be seen exactly as it came.
- The asset download had no design document, so the machine layout and lever follow the reference GIF in it.
- The supplied button sheets were cut into one image per state. The casino room, machine, coins and cards were modelled and rendered in Blender, and the sounds were generated with a Python script, all for this project.
- Fonts: [Lilita One](https://fonts.google.com/specimen/Lilita+One) for big words and [Titillium Web](https://fonts.google.com/specimen/Titillium+Web) for everything else. Its digits are all the same width, so counting numbers do not shake. Both are free under the SIL Open Font License, included in `Assets/UI/Fonts`.
- I directed the design and playtested it, and used Claude as an AI coding assistant.

## Project structure

```
Assets/
  Animations/      Lever pull and winning symbol pulse
  Editor/          Tools that create the prefabs, scene and WebGL build
  Prefabs/         Symbol, reel, coin, paytable row, popups and the card table
  Scenes/          SlotMachine.unity
  Scripts/
    Core/          Rules, balance, bonuses, RNG, reel motion and card shuffle (no Unity code)
    Effects/       Coins, lights, screen shake and big words
    Game/          Controller, reels, settings and sound
    UI/            HUD, lever, paytable, popup, settings, double or nothing and Follow the Ace
  Settings/        Machine settings and the four symbols
  Sounds/
  Tests/           Tests for payouts, risk, fairness, reel motion and the card shuffle
  UI/
    Fonts/         Two open fonts and their licences
    Shaders/       Draws lights so that they brighten what is behind them
    Sprites/       Supplied artwork in Buttons, Machine, Panels and Symbols;
                   Casino, Cards and Symbols3D were made for this project
  WebGLTemplates/  Page that keeps the game 16:9 at any window size
Build/WebGL/       Playable build
Docs/              Screenshots used on this page
```

Run the tests from Window > General > Test Runner > EditMode. The menu Slot Game > Build WebGL makes a new build.
