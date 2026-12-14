# Project context

This Unity project is my entry for **Tripothon S1.5 Game Jam: Chapter Zero**, hosted by Tripo AI.
Inside-style 2.5D puzzle game for the **Puzzle & Strategy** track. No Chinese cultural theme.

# Game concept

- **Premise:** the main character signs up for what he thinks is a "simple" experiment. Staff fit him
  with a device that "teleport-damages" him at set intervals.
- **Core loop:** his goal is just a short walk through the facility. Every time the device fires, he is
  teleported into a standalone puzzle world (not a parallel version of the facility). He must solve it
  to survive, or he dies. Puzzles mix action and logic, like the small encounters in Inside.
- **Climax:** he removes the device himself, attacks a guard and takes his gun. Shot targets get
  teleported the same way he does, but the player never sees where they go. A short taste at the end,
  not a combat system.
- **Cliffhanger ending:** a tough guard arrives, restrains him, and shocks or knocks him out with a device
  that also teleports him. It flashes through many teleport worlds/puzzles, leaving the player wondering
  what comes next.

Design notes:
- Aim for ~5–6 polished puzzles, 30–60 s each. Same controls everywhere (move, jump, grab/interact),
  one new idea per puzzle.
- Dying restarts the current puzzle instantly.
- The device's countdown is shown on the device itself (beeps, glow), not as a screen timer.
- Ending flashes: keep under ~3 per second, avoid full-screen flicker, and show a photosensitivity
  warning on the click-to-start screen.

## About me

- Solo developer. I know C#, GDScript and Unreal Blueprints.
- I make pixel art in Aseprite.
- I chat with Claude in English and Chinese.

## Tech setup

- Unity **6000.3.20f1** (Unity 6.3 LTS), **Universal 3D (URP)** template.
- Build target: **Web (WebGL)**. The game must be playable in a browser.
- macOS (Apple Silicon).
- Tripo models come in as FBX (direct import) or GLB (via the `com.unity.cloud.gltfast` package).

## Web build rules (always respect these)

- Final ZIP of the web build must be **under 100 MB**. Keep textures compressed, Tripo meshes
  simplified, audio compressed, and remove unused assets/packages.
- Player Settings > Web > Publishing Settings: keep **Decompression Fallback ON** (we don't control
  how the jam's arcade serves files).
- Browsers block audio until user input: the game starts with a "click to start" screen.
- Browser performance is lower than desktop: keep lights and post-processing modest,
  test on an average laptop. Keyboard + mouse controls with on-screen hints.
- Test with File > Build Profiles > Web > Build And Run (not by opening index.html directly).
- Make web test builds early and often.

## Jam rules that affect code and content

- Dates (UTC+8): creation started Dec 1, 2026. Submissions Jan 1–31, 2027 (closes Jan 31 23:59 UTC+8 =
  Jan 31 7:59 AM Pacific). Eligibility check Feb 1–3. Peer review + judging Feb 4–17.
  Winners late Feb – Mar 15. GDC showcase Mar 1–4.
- Theme: "Every Great Game Starts Somewhere." Build the most compelling opening / core loop of a game.
  Recommended 3–5 minutes of play, max 15. A finished, polished short experience beats a long rough one.
- Must genuinely use **Tripo Studio or Tripo API**, with proof (link Studio assets / API call counts).
  Other tools and third-party assets are allowed but must be disclosed in the devlog.
- The game must be new work made during the jam. Keep a dated devlog of development.
- The same project must NOT be entered in any other game jam during this competition.
- After the deadline, only technical fixes are allowed (no new content).
- Required submission: devlog, playable web build (link + ZIP < 100 MB), gameplay video (< 100 MB),
  game info (title, cover, track, description; concept ≤ 150 words), a 30–90 s "Beyond Chapter Zero"
  trailer (label real gameplay vs. concept), Tripo usage proof. Roadmap optional.
- Content rules: no extremism, graphic violence/gore, discrimination, or sexual content.

## Judging (design for this)

- Every game gets at least 8 blind peer reviews (4 same-genre, 4 other genres), 3–15 min each.
  Peer review only decides the shortlist, so **the first 30–60 seconds must hook a stranger**.
- Then 6–8 expert judges per track play ~10–15 shortlisted games; a global panel picks the overall top 3.
- Players' Choice comes from wishlist votes in the online arcade (web builds only). Top 10 on Jan 15
  get promotion + credits, so submitting early helps.
- I must also review other teams' games Feb 4–17.

## Tripo usage

- I have 25,000 Tripo credits (Studio). Roughly 25 credits per generated model.
- Record every Tripo asset used (links/screenshots) for the usage proof.
- AI meshes can be messy: prefer a stylized look (fog, silhouettes, strong lighting) that hides flaws.

## How to work with me

- Explain changes briefly before making big ones.
- Prefer simple, readable C# over clever abstractions; this is a one-month solo jam.
- After changes that could affect the web build, remind me to make a test web build.
