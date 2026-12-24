# Pumpkin Run

**Play it here: https://pumpkin-run.vercel.app**

![Main menu](docs/screenshots/menu.jpg)

Remember the dinosaur game that shows up when you are offline? Pumpkin Run started from that idea and grew into a full endless runner: five biomes, boss fights, power-ups, missions and a shop. The game logic is written in **C#** and runs in the browser with **Blazor WebAssembly**, on desktop and mobile. The in-game text is in Brazilian Portuguese.

## The game

### Run, jump, slide

![Gameplay in the graveyard](docs/screenshots/gameplay.jpg)

Hunters come along the ground and ninjas glide at head height, so each enemy asks for a different move. The candy arcs follow the exact curve of a jump: they are a reward and also a hint about when to leap. The top left corner shows score, distance, hearts and the Rage bar. The top right shows candies, seeds and active power-ups.

There are eight kinds of threats, introduced little by little: hunters, archers, ninjas, diving ninjas, bats, ghosts, tombstones and bosses. You can stomp most of them, shoot them with seeds, or slip past by a hair for bonus points.

### Changing scenery

![Storm forest with a platform](docs/screenshots/plataformas.jpg)

Every 400 meters the run enters a new biome with its own colors, silhouettes and weather: haunted village, graveyard, storm forest, infernal valley and frozen peak. Platforms offer a choice between the safe path and a row of candies. The blue glow is the shield, one of four power-ups along with the candy magnet, double points and slow motion.

### Boss fights

![Fight against the Ninja Master](docs/screenshots/chefao.jpg)

The first boss arrives at 700 meters, and two of them take turns from then on: the Chief Hunter and the Ninja Master. A warning on screen tells you whether the next attack should be jumped or ducked. Fight back with seeds, and grab the refills that keep coming during the battle.

### Pumpkin Rage

![Rage mode](docs/screenshots/furia.jpg)

Candies and defeated enemies fill the Rage bar. When it is full, Pumpkin grows, becomes invincible, smashes everything in the way and shoots without spending seeds.

### Shop and missions

![Shop](docs/screenshots/loja.jpg)

Candies buy permanent upgrades (hearts, seeds, longer power-ups and longer Rage) and six looks for Pumpkin.

![Missions](docs/screenshots/missoes.jpg)

Three missions are always active. Finishing one pays candies and brings in another, and they get harder and more rewarding over time. Progress, records and settings are saved in the browser.

### On your phone

![Mobile, landscape](docs/screenshots/mobile-deitado.jpg)

![Mobile, portrait](docs/screenshots/mobile-em-pe.jpg)

The game adapts to both orientations. In portrait the ground moves up, leaving room for your thumbs and the touch buttons.

## Controls

| Action | Keyboard | Touch |
| --- | --- | --- |
| Jump (again in the air for a double jump) | Space, W or Up | Tap the screen |
| Slide (in the air, falls faster) | S or Down | Swipe down or Slide button |
| Shoot seeds | X, F, D or Right | Shoot button |
| Rage | E or Shift | Rage button |
| Pause | P or Esc | Pause button |
| Mute | M | Settings menu |

## Running locally

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```bash
cd Pumpkin-Run
dotnet watch
```

The game opens at http://localhost:5203 and reloads when you change the code.

## Deploying to Vercel

Import the repository and keep **Root Directory** at the repository root (the default). The settings in `vercel.json` do the rest: `build.sh` installs the .NET SDK on the build machine and publishes a static site.

## Project structure

```
Pumpkin-Run/
  Game/         game rules in pure C#: physics, enemies, bosses, missions, shop, rendering commands
  Components/   screens and HUD in Razor
  Interop/      bridge between C# and the browser, plus synthesized sound effects
  wwwroot/      images, music, styles and the small JavaScript layer that draws on the canvas
```

On every frame, C# updates the world and packs the drawing commands into a single array. A small JavaScript module receives that array and paints the canvas, so the language boundary is crossed only once per frame to draw.

## Author

Developed by [Daniel Tomazi](https://www.linkedin.com/in/daniel-tomazi/). Licensed under the terms in [LICENSE](LICENSE).
