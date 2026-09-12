# Profiles — the data contract

What a profile is, how many a tablet holds, what identifies one, and — the part
that decides everything else — **how a seven-year-old says which one is theirs.**

This is the input `v3-A` needs before the schema can be shaped
([NEXT_TASKS.md](NEXT_TASKS.md) §3, "The v3 `SaveData` bump"). It is the
*contract*, not the screen: the profile-picker layout is `v3-B` and a later
brief. Everything here is a number or a rule Kai can build the data against
without waiting for a rect.

**The decision this rests on.** D9 is answered: **(b), name entry plus per-child
profiles**, riding the v3 bump. The argument is
[GROWTH.md](GROWTH.md) §11.6 — on a shared tablet a single save means the second
child of the day finds Today's Jobs already done by the first, and
`Stats.BestStreakDays` is a *device* statistic that the ISO evaluation cannot
use. Registers R10 (decided) and R11 (save shape).

**Still assumed, not answered: ages 6-12 at Grade 3 reading level** (D0). This
document is the one where that assumption costs the most. If the band were
Grade 4-6 the typed-name option below stops being a hazard and becomes merely a
slow afternoon, and my recommendation would change. **Ask the adviser before
the orientation day, not after.**

---

## 1. The shape, in one table

| Thing | Value | Why this and not something else |
|---|---|---|
| Profiles per tablet | **8**, plus one "new gardener" slot | §2 |
| Identity | `ProfileId`, a generated 32-character hex GUID | §3 |
| On disk | `profiles/<ProfileId>.json` (+ `.bak.json`, `.tmp.json`) | §3 |
| Enumeration | scan the directory; **no index file** | §3 |
| Order shown | `CreatedAtUnix` ascending, tie-break `ProfileId` | §4 |
| Display name | `PlayerName`, **1-14 characters** | §5 |
| Avatar | `AvatarId`, a pack sprite name, drawn at **≥ 144 units** | §6 |
| Who types the name | **the teacher, once, at setup** | §7 — the hard question |
| Who picks a profile | the child, every cold start, unless there is exactly one | §4 |
| Who deletes one | the teacher, behind the child-proof gate in Settings | [UI.md](UI.md) §6.9 |

---

## 2. Eight profiles, and where the eight comes from

The deployment is **25 students across 5-10 tablets**, so the arithmetic floor
is 25 / 5 = **5 children per tablet**.

Five is not the answer, because five is the answer only if every child gets the
same tablet every day. **They will not**, unless somebody makes them: with 5
tablets and no assignment, ten days of free choice puts all 25 profiles on every
tablet. So the contract has two halves and both are load-bearing:

1. **The teacher assigns children to tablets, and it is written into the
   orientation script.** This is not a limitation the software is working
   around — per-child data is only interpretable if a child's history lives in
   one place, so the assignment has to exist for the *evaluation* whether or
   not the software needs it.
2. **The software holds 8**, which is 5 plus slack for a mis-tap, a spare
   child, and the teacher's own demo profile.

**Eight is also what fits without a `ScrollRect`.** The profile picker will be a
card of rows or tiles, and every card in this game is bounded by the floor
device's 1821-unit canvas. On the badge/maker row shape — 120 tall, 10 apart,
in a card that is `568 + grid` ([UI.md](UI.md) §6.1) — nine rows is a 1728 card
and ten is 1858, which does not fit. So **nine rows is the hard ceiling and the
ninth is spent on "New gardener"**, leaving exactly eight children. The number
was not chosen and then justified; the card and the class size arrived at the
same place.

**When a tablet is full.** The ninth child gets a plain adult-facing sentence
where the "New gardener" row was — *"This tablet is full. Ask your teacher."* —
and the teacher's route is `Settings → Gardeners → remove`. This is the one
place in the game a child can be told "no", and it is acceptable because it is
not a dead end for the *child*: every profile already on the tablet still
opens, and the child's own tablet is elsewhere. It is a dead end for a
misconfigured deployment, which is what it should be.

---

## 3. What identifies a profile

**`ProfileId` — `System.Guid.NewGuid().ToString("N")`, 32 lowercase hex
characters.** It is generated once, written into the save, and used as the
filename stem.

**Not the name**, for three reasons and the first is the real one:

1. **Two Marias.** In a class of 25 Filipino schoolchildren, a first-name
   collision is likely, not hypothetical. Two profiles named "Maria" must be
   two profiles.
2. **A rename must not orphan a garden.** The teacher will fix a typo on day
   two. If the name is the key, that is a lost child's fortnight.
3. **Filenames.** Names carry `ñ`, accented vowels, spaces and periods (§5).
   `persistentDataPath` on Android is ext4 and would cope, but a save file the
   team may want to copy to a Windows machine to read should not depend on it.

```
Application.persistentDataPath/
  profiles/
    3f2a9c1e08b74d5a91c6e0f7b2d4a8c3.json
    3f2a9c1e08b74d5a91c6e0f7b2d4a8c3.bak.json
    7b1d0e4a...json
  profile.v2.json        ← the pre-migration single save, kept, never re-read
```

**The directory is the index; there is no index file.** An index is a second
source of truth that can disagree with the files beside it, and the failure —
a child's tile missing while their garden is intact on disk — is exactly the
kind a beta finds and nobody can debug in a classroom. A scan of eight small
files costs nothing. `FileSaveStore`'s existing temp-then-replace-then-backup
write is unchanged; it just happens inside `profiles/` and against a per-profile
name.

**A profile whose JSON will not parse falls back to its `.bak.json`**, exactly
as today. If both fail, the tile is still drawn, marked as needing the teacher,
and **the file is not deleted** — §4's no-unrecoverable-loss rule applies to a
corrupt file as much as to a good one.

**Migration v2 → v3.** The single root `profile.json` becomes profile #1: copied
to `profiles/<newGuid>.json` with `PlayerName` preserved (it will read
`"Gardener"`, which is honest), `CreatedAtUnix` preserved so it sorts first, and
`AvatarId` set to the first entry in §6's list. The original is then **renamed to
`profile.v2.json`, not deleted** — recoverable, and inert so a second launch
cannot migrate it twice. The fixture test
[ARCHITECTURE.md](ARCHITECTURE.md) requires loads a captured real v2 file and
asserts this shape.

---

## 4. Order, and when the child is asked

**Order: `CreatedAtUnix` ascending, tie-broken on `ProfileId`.**

> The tie-break is a random GUID, not creation order: two profiles the teacher
> makes in the same second sort **arbitrarily but stably** — the same way on
> every launch, which is the only property that matters here. Nobody should
> read the order of two same-second profiles as meaning anything.

Not "most recently played first", which is the obvious choice and is wrong here.
On a shared tablet the most recent player is precisely the child who is *not*
about to play, so recency ordering puts the wrong tile first — and worse, it
**moves the tiles**. For a child at the bottom of this age band, "mine is the
third one" is the entire interaction. A stable position is worth more than a
clever one. Total order, so two profiles made in the same second still sort the
same way on every launch.

**The picker is unskippable on a cold start — with one exception.** If a tablet
holds **exactly one** profile, open it and show no picker: that covers the
development machine, a 1:1 deployment, and the first launch after migration,
and it is safe because there is nobody else to be. At two or more, **always
ask**. A remembered "last gardener" would hand the second child of the day the
first child's garden, which is the single failure this whole feature exists to
prevent.

**Resuming from the background does not re-ask.** Android keeps this app alive
for hours ([UI.md](UI.md) §10); a child who checks the time and comes back must
land where they were, not at a picker. The gap that leaves — a tablet passed to
the next child without a cold start — is closed by **Settings → Switch
gardener**, which is a child-safe, non-destructive control and is specified in
[UI.md](UI.md) §6.9.

---

## 5. The name: 1 to 14 characters

**14, and it is a design budget rather than a technical limit.**

| Constraint | Number |
|---|---|
| Longest string that fits a picker row's well at TMP 40 | ~36 characters |
| "Start a new garden for" + a name, on one line at TMP 40 in a 664 well | ~34 total, so ~13 for the name |
| **The budget taken** | **14** |
| 14 characters at TMP 40 | ~269 units — fits every well in the game |

The confirmation sentence is the tightest well and it is the one that decides.
Rather than cut the budget to 13, [UI.md](UI.md) §6.9 puts the name **on its own
line** in every sentence that contains one, which buys a full 34-character line
and leaves 14 comfortable everywhere else.

Fourteen covers what the roster actually contains: *Kim Britney* (11),
*Jessica Mae* (11), *Maria Angelica* (14), *Christian A.* (12) — first name plus
whatever the teacher needs to tell two Marias apart, which is the real job the
budget has to do.

**Character set.** Letters including `ñ Ñ` and accented vowels, digits, space,
period, hyphen, apostrophe. Trim leading and trailing spaces, collapse doubles,
reject empty after trimming. **No emoji** — TMP renders a glyph the font atlas
does not hold as a blank box, and the pack ships one font. If a custom font is
ever swapped in, re-check `ñ`: it is Latin-1 and present in the default, and it
is the one character on this list a font substitution would break.

**Duplicate names are allowed and are not an error.** Two Marias is the real
world; the `ProfileId` keeps them apart and the avatar (§6) keeps the *children*
apart, which is the part that matters at the picker.

---

## 6. The avatar, and why the contract has one at all

**`AvatarId` — a pack sprite name, stored as a string.** Empty falls back to the
list's entry at the profile's index.

A pre-reading six-year-old cannot pick their name off a list of eight names.
They can pick the butterfly off a list of eight pictures, instantly and
correctly, on the first attempt and on the fiftieth. **The avatar is what makes
the picker operable for the bottom of the age band; the name is what makes the
data usable for the evaluation.** The contract carries both because dropping
either one breaks something that cannot be recovered later.

Eight, auto-assigned in order on creation so no two profiles on one tablet share
one, and changeable by the teacher:

| # | Sprite | Shape a child names |
|---|---|---|
| 1 | `reward_star` | star |
| 2 | `reward_heart` | heart |
| 3 | `butterfly` | butterfly |
| 4 | `icon_water_drop` | water drop |
| 5 | `tool_watering_can` | watering can |
| 6 | `tool_basket` | basket |
| 7 | `tool_seed_packet` | seed packet |
| 8 | `tool_glove` | glove |

Chosen for **silhouette**, not colour: radial, lobed, winged, teardrop,
can-and-spout, woven bowl, rectangle, hand. No two converge in greyscale and
none of the eight is told apart from another by hue alone, which is [UI.md](UI.md)
§8's rule applied to the one screen where getting it wrong means a child plays
as somebody else.

**The crops are deliberately not on this list.** `tomato_3_ripe` and its three
siblings are the obvious choice and they fail: [UI.md](UI.md) §6.2 established by
looking that a plant sprite turns to a green smear below about 144 units, and
pechay fails first. That gives the picker screen a constraint to inherit:

> **An avatar is never drawn below 144 units.** A 120-tall row cannot hold one,
> so the profile picker is a **tile grid, not a list** — which is a `v3-B`
> decision this contract is making early because it falls out of the art.

---

## 7. How a seven-year-old enters a name

This is the question the rest of the document is arranged around, and the honest
answer is that **the child should never do it.**

### The three options, costed

**(a) The child types it.** A `TMP_InputField` over the Android soft keyboard.

- Unity's `TouchScreenKeyboard` does not reliably lift the canvas on Android,
  so in portrait the keyboard covers the field the child is typing into. That
  is fixable and it is a day of somebody's life.
- A six-year-old at the bottom of the band cannot reliably spell their own
  name, and predictive text will help by replacing it with a word.
- It is the **only** keyboard surface in the entire game: a one-off interaction
  pattern, which §1 of [UI.md](UI.md) calls a bug, and a one-off bug surface on
  the one day 25 children are watching.
- 25 children typing is a real fraction of the orientation day's budget, and
  the orientation day is one day in Ch. III's plan.
- Cost `[M]`, and the highest-variance item in the beta.

**(b) The child picks a preset identity.** A grid of avatars, no names, no
keyboard.

- Perfect for the child: `[S]`, no validation, no character set, no keyboard,
  no spelling. A six-year-old cannot get this wrong.
- **And it breaks the evaluation.** A profile called "the butterfly one" maps to
  a student on the roster only through a paper sheet the teacher maintains for
  two weeks. Lose the sheet and 25 children's data is anonymous — which is
  fatal to an instrument built on 25 *named* respondents.

**(c) The teacher types the names once, at setup.** The child only ever picks.

- The keyboard hazard does not disappear; it **moves to somebody who can spell
  and type**, on the day they are already handling thirty tablets. Ch. III's
  Implementation Plan calls that day "Installation and Setup" and it is exactly
  where this belongs.
- Real names, no mapping sheet, no anonymised data.
- Cost `[S]` **on top of the schema**. The name field lives in the profile
  picker's **teacher mode** (`v3-B`), beside the profiles it adds and renames —
  and the *gate* that reaches teacher mode is [UI.md](UI.md) §6.9's, a 2000 ms
  hold on the Settings panel's `Gardeners` row. **One gate, one keyboard, and
  they are in two different places on purpose:** Settings owns the lock, the
  picker owns the operations, so there is no second screen with its own
  keyboard handling and no second way in.
- The risk it carries is the gate: if "New gardener" is child-reachable, a class
  will make profiles all afternoon and fill the tablet. That is a real risk and
  it is a solved one — the gate is the same child-proofing "remove a gardener"
  needs, specified once in §6.9.

### Recommended: (c), with (b)'s avatar riding on top of it

**The teacher types the name; the child taps a tile that carries the avatar
*and* the name.** Not one or the other:

- The **avatar** is what a pre-reader recognises, and it is why the child never
  needs an adult to find their garden.
- The **name** is what the teacher reads over a shoulder and what the export
  carries, and it is why the evaluation has 25 named respondents rather than 25
  animals.
- **No child ever meets a keyboard**, which is the whole point of not choosing
  (a).

(a) is explicitly not built. If Jerry wants children typing their own names, say
so before v3-A: it is not a variation on this, it is a different `[M]` with a
different risk profile, and it wants its own usability test with three children
before 25 see it.

---

## 8. What v3 adds to `SaveData`

Three fields, all `JsonUtility`-safe public primitives, on top of the challenge
fields [GROWTH.md](GROWTH.md) §7.6 specifies:

| Field | Type | Notes |
|---|---|---|
| `ProfileId` | `string` | the 32-hex GUID; redundant with the filename, and self-describing if a file is copied off the tablet |
| `AvatarId` | `string` | a pack sprite name; empty means "use the list position" |
| `PlayerName` | `string` | **already exists**; stops being `"Gardener"` and starts being 1-14 real characters |
| `CreatedAtUnix` | `long` | **already exists**; becomes the picker's sort key, so it must be preserved across migration rather than stamped fresh |

**What does *not* go in `SaveData`**, and the line is the same one
[NEXT_TASKS.md](NEXT_TASKS.md) §5 draws for mute: a profile holds what belongs to
a *child*, and `PlayerPrefs` holds what belongs to a *tablet*. Mute, the tip
bag's cursor (`lgh.tips.current`) and the helper index
(`lgh.helper.current`) are the tablet's and stay where they are — a child who
switches gardener must not take the mute setting with them, and a teacher who
mutes a tablet must not have it un-mute when the next child picks their tile.

**There is no "last gardener" key.** §4 explains why: on a shared tablet,
remembering is the bug.

---

## 9. ISO/IEC 25010

- **Operability.** No child in the deployment ever meets a soft keyboard.
  Choosing a profile is one tap on a tile whose position never changes between
  launches, at a target §6.9's floor and [UI.md](UI.md) §7's factors both clear
  comfortably; picking the wrong one is undone by *Switch gardener*, which is
  one tap and loses nothing.
- **User-error protection.** A child cannot create a profile, cannot rename one,
  and cannot delete one — all three are behind the teacher gate. The only
  child-reachable mistake is picking somebody else's tile, and that is
  non-destructive until they tap a plot, which is exactly why the avatar has to
  be recognisable rather than merely present.
- **Learnability.** The picture carries the meaning for a child who cannot read
  the name, and the name carries it for a child who can — [UI.md](UI.md) §1's
  "icon *and* word where the icon is not unambiguous", applied to identity.
- **Functional appropriateness.** The IPO model lists "User Information" as a
  system input and until now `PlayerName` was always the literal string
  `"Gardener"`. After v3 the claim is true.
- **What it makes measurable.** Per-child completion rate, per-child
  `BestStreakDays`, per-child quiz history — the three measures
  [GROWTH.md](GROWTH.md) §10 needs for objective 1(d) and which do not exist
  under one save per device.

---

## 10. Requires manuscript revision

| # | Claim | What this contract does to it | Cost |
|---|---|---|---|
| R10 | IPO "User Information" as a system input | **Satisfied, not revised.** The child's name becomes a real input. If Ch. III's Implementation Plan does not already give the teacher a roster-entry task on the "Installation and Setup" day, **it needs one sentence** — that is where the names are typed | `[S]` |
| R11 | The save-file shape, wherever Ch. III documents it | Three fields added and the file moves to `profiles/<id>.json`. Update the diagram or table with the v3 bump, not before | `[S]` |
| **new** | Whoever the manuscript says enters the name | **Check it.** If the IPO or a use-case diagram shows the *child* entering their name, this contract has the *teacher* doing it, and that is a one-clause edit. Flagged for the register as a check rather than as a known conflict — the manuscript text has never been readable in a working session | `[S]` if it conflicts |

Nothing here contradicts a locked constraint: still offline, still standalone,
still one JSON file per profile in `persistentDataPath`, still no account and no
network. **No data leaves the tablet**, which is the answer to the only question
a parent-consent form is going to ask about this feature.
