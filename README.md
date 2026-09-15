# Little Garden Helpers

A child-friendly gardening simulation game with interactive learning elements.

Capstone project — BSIT, College of Information Technology and Computer Studies,
Pamantasan ng Lungsod ng Muntinlupa, 2026.
Jessica Mae A. Dolenzo · Miles G. Gonzales · Kim Britney J. Surigao

## What it is

Children plant seeds, water them, pull weeds, watch crops grow on a real-world
clock, and harvest — earning points, coins, badges, and achievements along the
way, with educational lessons, mini-games, and quizzes woven through. Built for
Android tablets and phones, with a Windows build for classroom computers.

## Repository layout

```
docs/                       Setup, stack decisions, and the art pack
art/svg/                    Editable SVG sources for the 2D asset pack
audio/sound-pack.json       Index of the generated sound pack
Open Little Garden Helpers.bat   Opens the Unity project at the correct root
tools/setup-git.ps1         Per-machine Git + LFS + merge-tool setup
tools/art/                  Generator that builds the 2D asset pack
tools/audio/                Generator that builds the sound pack
src/LittleGardenHelpers/    The Unity project
```

## Getting started

**New to the project? Read [docs/HANDOFF.md](docs/HANDOFF.md) first.** It says
which branch holds the current game (not `main`), who decides what, and what
work is half-finished.

Double-click **`Open Little Garden Helpers.bat`** to open the project in Unity.
Never double-click `Garden.unity` in Explorer and never point Unity Hub at a
subfolder — Unity turns whatever you hand it into a new, empty project, which
looks exactly like the scene going missing. See docs/SETUP.md if it happens.

Read **[docs/SETUP.md](docs/SETUP.md)** — it covers installing Unity, opening
the project container, and wiring up Git. Do not skip step 4.

For how the game is put together and where a new piece of work belongs, see
**[docs/ARCHITECTURE.md](docs/ARCHITECTURE.md)**.

For why the stack is what it is, and the manuscript constraints behind it, see
**[docs/TECH_STACK.md](docs/TECH_STACK.md)**.

## Art

The game ships its own 2D sprite pack — 84 sprites covering four crops at four
growth stages each, the plot, tools, rewards, UI, background scenery, the two
garden helpers and the Loading screen's swappable wallpaper. The PNGs are committed, so opening the project needs nothing
extra; changing a sprite means rebuilding it from the SVG sources with Node.

See **[docs/ART.md](docs/ART.md)**, and
[docs/art/contact-sheet.png](docs/art/contact-sheet.png) for the whole pack on
one page.

How those sprites are arranged into a screen a child can operate — layout,
type scale, touch targets, contrast — is **[docs/UI.md](docs/UI.md)**, with
[docs/art/ui-preview.png](docs/art/ui-preview.png) showing the garden screen at
the size a child actually sees it.

## Audio

The game also makes its own sound — 20 clips covering four shuffled music beds,
interface sounds, a looping outdoor ambience with occasional birds, and the
seven gameplay effects. Like the sprites, every clip is generated from code, so
the pack is reproducible and needs no third-party licence.

See **[docs/AUDIO.md](docs/AUDIO.md)**.

## Architecture in one paragraph

Game rules live in `LGH.Core`, a plain-C# assembly with **no Unity engine
reference** — growth, quizzes, rewards, and the save schema. `LGH.Runtime` is the
thin Unity shell that renders and persists. This split is what lets the growth
model be tested in milliseconds instead of by waiting real hours, and it is what
makes the project's ISO/IEC 25010 *maintainability* claim something we can
actually demonstrate.

The long version — the three tiers, the manager layer, the scene hierarchy, and
a "where do I put a new X?" table — is in
**[docs/ARCHITECTURE.md](docs/ARCHITECTURE.md)**.

## Running the tests

In Unity: **Window → General → Test Runner → EditMode → Run All**.
