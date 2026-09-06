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
docs/                       Setup and stack decisions
Open Little Garden Helpers.bat   Opens the Unity project at the correct root
tools/setup-git.ps1         Per-machine Git + LFS + merge-tool setup
src/LittleGardenHelpers/    The Unity project
```

## Getting started

Double-click **`Open Little Garden Helpers.bat`** to open the project in Unity.
Do not browse to it by hand — Unity turns any folder you point it at into a new,
empty project, which looks exactly like the scene going missing.

Read **[docs/SETUP.md](docs/SETUP.md)** — it covers installing Unity, opening
the project container, and wiring up Git. Do not skip step 4.

For why the stack is what it is, and the manuscript constraints behind it, see
**[docs/TECH_STACK.md](docs/TECH_STACK.md)**.

## Architecture in one paragraph

Game rules live in `LGH.Core`, a plain-C# assembly with **no Unity engine
reference** — growth, quizzes, rewards, and the save schema. `LGH.Runtime` is the
thin Unity shell that renders and persists. This split is what lets the growth
model be tested in milliseconds instead of by waiting real hours, and it is what
makes the project's ISO/IEC 25010 *maintainability* claim something we can
actually demonstrate.

## Running the tests

In Unity: **Window → General → Test Runner → EditMode → Run All**.
