<p align="center">
  <img width="128" alt="TSG Lazer" src="assets/tsg.png">
</p>

# TSG Lazer

Game client of [taksiegra](https://osu.taksiegra.ovh), a private osu! server. It is a fork of
[osu!lazer](https://github.com/ppy/osu) by ppy and works only with our server.

It is not an official osu! client and has nothing to do with ppy Pty Ltd. Please don't report its bugs there.

**Download:** [Windows and Linux](https://osu.taksiegra.ovh/docs/lazer), with a guide. The game updates itself.

All changes are on the branch `tsg`; `master` is only a copy of the original.

## What is different

### One server with stable
- The same account, profile, friends, scores and rankings as in osu! stable on taksiegra.
- Score, accuracy, grade and pp are those of stable, also during a play. pp is counted by the same library as on the
  server ([`tsg-pp`](tsg-pp)), so the counter shows what the ranking will.
- Every mod is saved. Daycore and any speed of DT, NC, HT and DC are ranked.
- Relax and Autopilot have their own rankings and profiles. Relax can't be failed, like in stable, unless it is allowed in the mod.
- Chat shared with stable and the website, spectating between both clients and uploading maps from the editor to our
  server.
- Multiplayer rooms shared with stable, or only for this client: when you want it or when a room uses something stable does not have.
- Maps uploaded to our server, medals, badges, clans, comments and the changelog from our website.

### TSG!cheat
Cheats that are turned on like mods, with rankings of their own (Cheat, Cheat + Relax). They never count in the normal
modes. Every mode has its own set:

- **Aim Assist** in a few kinds, **Relax Cheat** (the game taps), **Timewarp** (0.5x to 2.0x), **AR Changer**,
  **Hidden Remover** and **Flashlight Remover** in osu!.
- osu!taiko has Relax Cheat and **Scroll Speed Changer**, osu!catch **Auto Dash**, **Catch Assist**, **Catch Guide** (arrows) and AR Changer,
  osu!mania Relax Cheat. Timewarp and both removers are in all of them.

The rankings start from zero every quarter. The past seasons stay in the game and on the website, and every play says which
season it is from.

The cheats help, they don't play. Aim Assist adds only what is missing to hit a circle or to stay on a slider, and Catch
Assist knows the best place to stand in the whole map, but the player has to go there.

### Training center
- Counts how you hit jumps and streams from your replays, also those of osu! stable on your computer. Only the numbers
  are sent, the replays stay on the disk.
- A plan for today with exercises and maps of your level, and practice of a chosen skill, with mods.

### TSG!tilt
- A duel over three covered maps with cards, silly rules and a limit of nerves
  ([how it is played](https://osu.taksiegra.ovh/docs/tilt?lang=en)). Everybody gets maps of their own level.
- It has seasons like TSG!cheat, with a ranking for each of them.
- The opponent can be another player or **tsgsama**, a program which learns osu! on our server like a player. She is only
  available there, and for now there are no plans to put her on GitHub.

### Videos of replays
- One button in the settings sends your skin and settings, so that videos of replays recorded by our website and Discord bot
  look like your game. The videos of taiko, catch and mania are recorded by this client.

### Smoother
- Fewer pauses and less work for every frame, in play, in song select and with storyboards. It is made mostly of patches by others,
  see [below](#licence-and-credits). Hits, scores and replays stay exactly the same, every change was compared on replays.

### Separate from the official client
- Its own data folder, settings, name, icon, updates and Discord status. It can be installed next to osu! stable and
  osu!lazer and touches neither of them.
- Its own fonts, TSG Sans and TSG Numeric, because the ones of osu! may not be given away.
- On Linux the graphics settings say whether the game runs on Wayland, X11 or XWayland.
- **Gamma** of the game itself, in the graphics settings and in the visual settings of a map. The rest of the screen
  stays as it is, and it can be limited to gameplay.
- Errors are sent to our server, not to ppy.
- Playlists, daily challenge, quick play and ranked play are hidden.

## Building

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```bash
git clone -b tsg https://github.com/python0n/osu
git clone -b tsg https://github.com/python0n/osu-framework
cd osu
dotnet run --project osu.Desktop -c Release
```

The client needs [our version of osu-framework](https://github.com/python0n/osu-framework/tree/tsg) in the folder next to
it, with the changes which make it smoother.

The pp library is already built in `osu.Desktop/native`; [`tsg-pp`](tsg-pp) says how to build it again.

To use the client with another server, change the addresses in `osu.Game/Online/TsgEndpointConfiguration.cs` and in
`osu.Desktop/Updater/VelopackUpdateManager.cs`, and the Discord application in `osu.Desktop/DiscordRichPresence.cs`.

## The rest of the server

- [tsg-lazer](https://github.com/python0n/tsg-lazer): the gateway this client talks to
- [bancho.py-ex](https://github.com/python0n/bancho.py-ex): the osu! server
- [Shiina-Web](https://github.com/python0n/Shiina-Web): the website
- [pp-lab](https://github.com/python0n/pp-lab): pp calculator and reworks

## Licence and credits

The code is under the [MIT licence](LICENCE), like the original. osu! is made by
[ppy and contributors](https://github.com/ppy/osu/graphs/contributors); the names "osu!" and "ppy" belong to
ppy Pty Ltd. Game resources come from [osu-resources](https://github.com/ppy/osu-resources) and have a licence of their
own. The fonts are our own ones, TSG Sans and TSG Numeric, made from
[Quicksand](https://github.com/andrew-paglinawan/QuicksandFamily) and
[Michroma](https://github.com/googlefonts/Michroma-font) (SIL OFL 1.1), because Torus and Venera can't be given away for free.
pp is counted by [akatsuki-pp](https://github.com/osuAkatsuki/akatsuki-pp-rs) (MIT).

Performance work, both under the MIT licence:

- [lazer-but-fast](https://github.com/shavitush/lazer-but-fast) by shavitush: most of the patches of the game and of
  osu-framework which make it smoother ([licence](LICENCE-lazer-but-fast)).
- [lazer-input-and-audio](https://github.com/xxrgo/lazer-input-and-audio) by xxrgo: less work for lookups of objects,
  replays and counters during a play.

Fork maintained by [python0n](https://github.com/python0n).
