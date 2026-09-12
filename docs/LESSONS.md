# The learning content

Every lesson page, question, answer and explanation in the game, why each fact
is the fact it is, and the string budget each one had to fit.

[UI.md](UI.md) §6 is the panel these strings are shown on and §6.8 is the
narrator that speaks the lesson pages. This is the *content*: what the child
reads, not where it sits. If the two disagree about a well width, UI.md is
right and something here needs shortening.

**Starter content is generated, not hand-authored.**
[ARCHITECTURE.md](ARCHITECTURE.md) §4: `Scripts/Editor/QuizContent.cs` writes
the assets under `Assets/_Project/Resources/Content/`, so this document is the
source and the asset is the build output. Editing an asset in the Inspector and
not editing this file means the next **Build Sample Garden Scene** silently
throws the edit away.

---

## 0. The assumption this content is set to

**Ages 6-12, Grade 3 reading level** — UI.md §0's assumption, unchanged and
still unconfirmed. It is the single number that decides everything below:
sentence length, whether a question can hold a negative ("Does it *keep*
growing?"), and whether a word like *stringy* or *energy* can appear at all.

If the beta turns out to be Grade 4-6 only, this content is **too easy, not too
hard** — the fix is to lengthen the lesson pages and add a fourth choice, not to
rewrite. If it is Grade 1-2, three of the questions below have to lose their
double clause. Ask the adviser once and then treat it as fixed.

Every string here was written to these rules:

- One idea a sentence. Nothing over about 14 words.
- No word a Grade 3 reader has not met. *Photosynthesis* is out; *leaves catch
  sunlight and make food* is in.
- No "&", no em dash, no parentheses in child-facing text. The one exception
  already in the build is `(eggplant)` glossing *talong* in Garden Basics, and
  it stays because it is a gloss, not a sentence.
- Both names for the crops the child's family uses two names for. **Talong**
  appears beside **eggplant** because the packet in the seed picker says
  *Eggplant* and the child's mother says *talong*, and a game that only knows
  one of those is teaching a smaller thing than it could.

---

## 1. The three lessons, and why these three

| # | id | Title | What it teaches | Ties to |
|---|---|---|---|---|
| 1 | `garden-basics` | Garden Basics | What a plant needs: water, sun, soil, time, no weeds | already shipped |
| 2 | `garden-crops` | Our Four Vegetables | The four real crops, one fact each a teacher can check | the seed picker's four packets |
| 3 | `seed-to-harvest` | From Seed to Harvest | The four growth stages, and the rule that growth stops without care | `GrowthSimulator`'s own model |

**Lesson 3 is the one that earns the game its educational claim.** The
manuscript says the software teaches "real-world plant growth cycles"; lesson 3
teaches the *same four stages the simulation runs* — seed, sprout, leafy, ripe —
and the *same rule the simulation enforces*: growth accrues only while the plant
is watered and the weeds are below the stall threshold
([TECH_STACK.md](TECH_STACK.md), "Growth model"). A child who reads lesson 3
understands why the plot did nothing overnight. That is the difference between a
quiz bolted onto a game and a quiz about the game.

**Three, not four.** The learning panel reuses its three answer rows as the
lesson picker (UI.md §6.8), so **three is a hard ceiling** until somebody adds a
`ScrollRect` — the same documented ceiling BadgesPanel has at ten badges. A
fourth lesson is a backlog item before it is a content edit.

**Question order.** The correct answer moves around in every quiz, and the three
quizzes use three different sequences, so a child who memorised "it is usually
B" in Garden Basics gains nothing in the other two:

| Quiz | Correct-answer positions | A / B / C |
|---|---|---|
| Garden Basics | 1, 0, 2, 1, 2, 0, 1, 2 | 2 / 3 / 3 |
| Our Four Vegetables | 1, 2, 0, 2, 1, 0, 1, 2 | 2 / 3 / 3 |
| From Seed to Harvest | 0, 2, 1, 0, 2, 1, 2, 0 | 3 / 2 / 3 |

`QuizSession` deliberately does not shuffle (its own class comment says why:
the correct answer is stored as an index and shuffling means remapping it), so
the balance has to be authored, and this table is how it is checked.

---

## 2. Lesson 2 — Our Four Vegetables (`garden-crops`)

### Lesson pages

1. Our garden grows four vegetables: tomato, eggplant, okra and pechay. Many
   Filipino families grow all four at home.
2. A tomato starts out green. It turns red when it is ripe. A tomato plant
   needs plenty of sun. We eat the red fruit.
3. Eggplant is called talong. Its fruit is long, purple and shiny. Okra grows
   green pods. We pick okra while the pods are still small.
4. Pechay is a leafy vegetable. We eat its green leaves and white stalks. It
   grows fastest of the four. It is ready in about one month.

### Questions

| # | Prompt | A | B | C | Correct | Explanation |
|---|---|---|---|---|---|---|
| 1 | Which vegetable turns from green to red? | Pechay | Tomato | Okra | **B** | A tomato is green first. It turns red when it is ripe. |
| 2 | What is the Filipino name for eggplant? | Okra | Pechay | Talong | **C** | Eggplant is called talong. Its fruit is long and purple. |
| 3 | Which part of pechay do we eat? | The leaves and stalks | The roots | The seeds | **A** | Pechay is leafy. We eat its green leaves and white stalks. |
| 4 | When is okra best to pick? | When it is very long | When it turns brown | When the pod is still small | **C** | Small okra pods are soft to eat. Big ones get tough. |
| 5 | Which of these is ready to eat first? | Eggplant | Pechay | Tomato | **B** | Pechay is ready in about one month. The others take longer. |
| 6 | What colour is the talong in our garden? | Purple | Orange | Blue | **A** | The talong in our garden is deep purple and shiny. |
| 7 | Which vegetable gives us a green pod? | Pechay | Okra | Tomato | **B** | The green okra pod grows after its flower falls off. |
| 8 | Why is it good to grow vegetables at home? | They cost more money | They take a long time | We get fresh, healthy food | **C** | Food from your own garden is fresh, healthy and cheap. |

---

## 3. Lesson 3 — From Seed to Harvest (`seed-to-harvest`)

### Lesson pages

1. Every plant grows in four steps: seed, sprout, leafy plant, and ripe. Watch
   your plot and you will see all four.
2. A seed is asleep. Water and warm soil wake it up. A small sprout pushes out
   of the ground and opens its first leaves.
3. A plant only grows while it has water and no weeds. Dry soil or too many
   weeds make it stop and wait for you.
4. When the food is ripe it is ready to pick. Pick it gently. On some plants,
   picking the ripe food helps new food grow.

### Questions

| # | Prompt | A | B | C | Correct | Explanation |
|---|---|---|---|---|---|---|
| 1 | What comes first when a plant grows? | A seed | A ripe fruit | Many leaves | **A** | Every plant begins as a seed. The seed grows into a sprout. |
| 2 | What wakes a sleeping seed up? | A loud noise | Cold ice | Water and warm soil | **C** | A seed wakes up when the soil is warm and you give it water. |
| 3 | What is a sprout? | A weed | A baby plant with new leaves | A ripe fruit | **B** | A sprout is a baby plant. Its first small leaves have opened. |
| 4 | What do the leaves do for the plant? | They make food from sunlight | They hold the water | They keep the weeds away | **A** | Leaves catch sunlight and turn it into food for the plant. |
| 5 | Your plant is dry. Does it keep growing? | Yes, it grows faster | Yes, it grows the same | No, it waits for water | **C** | A plant only grows while it has water. Dry soil makes it wait. |
| 6 | Too many weeds are growing in your plot. What happens? | The plant grows faster | The plant stops growing | Nothing changes | **B** | Weeds take the water and the food. Your plant stops growing. |
| 7 | What should you do with ripe food in your garden? | Leave it on the plant | Pull the whole plant out | Pick it gently | **C** | Pick ripe food gently. On some plants, more food then grows. |
| 8 | You watered and weeded your plot today. What happens next? | Your plant keeps growing | Your plant stops | Your plant turns into a weed | **A** | Watering and weeding are what let a plant keep growing. |

**Questions 5, 6 and 8 are the game's own rule, asked back.** They are the three
a panelist should be pointed at when the question is "what does the software
actually teach": the child is being asked to predict what `GrowthSimulator`
will do, and the garden then does it.

---

## 4. The facts, and where each one comes from

Teachers will check these. Every claim below is one a Philippine home gardener
or an agriculture teacher would recognise, and each is deliberately hedged where
the truth has exceptions.

| Claim | Status | Note |
|---|---|---|
| Tomato is green first and red when ripe | safe | Standard for the red field varieties grown here. |
| Tomato needs plenty of sun | safe | Fruiting vegetables want roughly six hours or more. "Plenty of sun" avoids naming a number. |
| Eggplant is *talong* | safe | The Filipino name. Kept beside the packet's own "Eggplant". |
| Talong is long, purple and shiny | **hedged on purpose** | Q6 asks "the talong **in our garden**", not "all eggplant". White and green varieties exist; the sprite is purple and the question is about the sprite. |
| Okra grows green pods, picked small | safe | Pods turn woody and fibrous as they lengthen; "big ones get tough" is the version a child can act on. |
| The okra pod grows after its flower falls off | safe | The pod develops from the flower. Safer than teaching flower anatomy at Grade 3. |
| We eat pechay's leaves and stalks | safe | Both are eaten. |
| Pechay is ready in about one month | safe | ~30 days is the usual figure and it already appears as a loading tip ("Pechay leaves are ready in one month"). |
| Pechay is the fastest of the four | safe | And it is why `docs/GROWTH.md` §3.1 makes Pechay the fast demo crop — the fiction and the fact agree. |
| Four steps: seed, sprout, leafy, ripe | safe **and internal** | These are the game's own four stages. Not a botanical taxonomy, and it does not claim to be one. |
| A seed needs water and warm soil to wake up | safe | Germination wants moisture and warmth. "Wake up" instead of "germinate". |
| Leaves catch sunlight and make food | safe | Photosynthesis without the word. |
| Picking ripe food helps new food grow | **hedged on purpose** | "On some plants" — true of tomato and okra, which keep fruiting; not of pechay, which is harvested whole. |
| Growth stops without water, or under weeds | safe **and internal** | This is the simulation's rule, stated in TECH_STACK.md, and it is a true thing about gardens. |

**Numbers avoided.** No day counts anywhere except pechay's "about one month",
which is both accurate and already on screen elsewhere. A child cannot check
"60 to 80 days" and a teacher can argue with it.

---

## 5. String budget — every field, worst case measured

Well widths from UI.md §6 and §6.8; line counts from `preview-ui.mjs`'s own wrap
heuristic (0.48 em a character at the given size), which is the same function
the previews are drawn with.

| Field | Well | Size | Max lines | Worst in the new content | Verdict |
|---|---|---|---|---|---|
| `title` | 620 | 56 | 1 | "From Seed to Harvest", 20 ch, 1 line | fits (23 ch is the ceiling) |
| `lessonPages` | 700 x 288 | 40 | 6 | 132 ch, **4 lines** | fits, 2 lines spare |
| Question prompt | 736 | 40 | 3 | 58 ch, **2 lines** | fits |
| Choice label | 664 x 104 | 40 | **2** | 28 ch, **1 line** | every new choice is one line |
| `Explanation` | 664 x 152 | 40 | 3 | 62 ch, **2 lines** | fits |
| Picker row label | 600 | 40 | 1 | 20 ch, 1 line | fits with the tick and the key beside it |

**A choice label may not exceed two lines, and one is the target.** The row is
132 tall and `button_cream`'s base plate takes the bottom of it, so a *third*
line is not clipped by the label rect, it is drawn through the button's own
shadow. This was found by rendering it, not by arithmetic — an earlier draft put
the word "Done" on a second line in the picker and it came out through the
plate. See UI.md §6.8.

Garden Basics, for comparison, has a 40-character two-line choice and an
87-character three-line explanation. Both fit; both are at the ceiling. The new
content is deliberately shorter than the content that already ships.

**Re-check after any edit:** the wrap heuristic lives in
`tools/art/preview-ui.mjs`, and the fastest check is to put the new string in
`LONGEST_PAGE` / `LONGEST_EXPLANATION` there and run
`node preview-ui.mjs quiz step=lesson 0.703`.

---

## 6. What Kai builds

`QuizContent.cs` today writes **one** asset from a single `AssetPath` const. It
becomes three. The shape of that change is Kai's call; what this document fixes
is the strings, the ids, the order and the correct indices.

Three things the change needs beyond the strings:

1. **`QuizAsset.displayOrder`** — a new `public int displayOrder;` beside `id`,
   because the picker's rows must be in a stable order and
   `Resources.LoadAll` promises none. Same field and same reason as
   `PlantDefinitionAsset.displayOrder`. It is a ScriptableObject field, **not**
   save data: no `schemaVersion` bump, no migration.
   Order: `garden-basics` 0, `garden-crops` 1, `seed-to-harvest` 2.
2. **`ResourceSystem.AllQuizzes`** — an ordered `IReadOnlyList<QuizAsset>`
   alongside the existing `Quiz(id)` dictionary lookup, sorted by
   `displayOrder` then `title`, exactly as `AllPlants` is.
3. **Ids are permanent.** `garden-crops` and `seed-to-harvest` are written into
   `QuizHistory` and `CompletedLessonIds` in every save file the moment a child
   finishes one. `QuizAsset.id`'s own tooltip says it: never rename after
   release.

### Copy-paste content

Drop these two blocks into `QuizContent.cs`. `Q(...)` is the helper already at
the bottom of that file and is unchanged.

```csharp
// ---------------------------------------------------------------------------
// Lesson 2 - the four crops the art pack ships and the seed picker offers.
// Facts and their hedges: docs/LESSONS.md §4.
// ---------------------------------------------------------------------------
quiz.id = "garden-crops";
quiz.title = "Our Four Vegetables";
quiz.displayOrder = 1;

quiz.lessonPages = new[]
{
    "Our garden grows four vegetables: tomato, eggplant, okra and pechay. " +
    "Many Filipino families grow all four at home.",

    "A tomato starts out green. It turns red when it is ripe. A tomato plant " +
    "needs plenty of sun. We eat the red fruit.",

    "Eggplant is called talong. Its fruit is long, purple and shiny. Okra " +
    "grows green pods. We pick okra while the pods are still small.",

    "Pechay is a leafy vegetable. We eat its green leaves and white stalks. " +
    "It grows fastest of the four. It is ready in about one month."
};

quiz.questions = new List<QuizQuestion>
{
    Q("c-tomato", "Which vegetable turns from green to red?",
        new[] { "Pechay", "Tomato", "Okra" }, 1,
        "A tomato is green first. It turns red when it is ripe."),

    Q("c-talong", "What is the Filipino name for eggplant?",
        new[] { "Okra", "Pechay", "Talong" }, 2,
        "Eggplant is called talong. Its fruit is long and purple."),

    Q("c-pechay-part", "Which part of pechay do we eat?",
        new[] { "The leaves and stalks", "The roots", "The seeds" }, 0,
        "Pechay is leafy. We eat its green leaves and white stalks."),

    Q("c-okra-pick", "When is okra best to pick?",
        new[] { "When it is very long", "When it turns brown", "When the pod is still small" }, 2,
        "Small okra pods are soft to eat. Big ones get tough."),

    Q("c-fastest", "Which of these is ready to eat first?",
        new[] { "Eggplant", "Pechay", "Tomato" }, 1,
        "Pechay is ready in about one month. The others take longer."),

    Q("c-talong-colour", "What colour is the talong in our garden?",
        new[] { "Purple", "Orange", "Blue" }, 0,
        "The talong in our garden is deep purple and shiny."),

    Q("c-okra-pod", "Which vegetable gives us a green pod?",
        new[] { "Pechay", "Okra", "Tomato" }, 1,
        "The green okra pod grows after its flower falls off."),

    Q("c-why", "Why is it good to grow vegetables at home?",
        new[] { "They cost more money", "They take a long time", "We get fresh, healthy food" }, 2,
        "Food from your own garden is fresh, healthy and cheap.")
};
```

```csharp
// ---------------------------------------------------------------------------
// Lesson 3 - the four growth stages the simulation runs, and the rule it
// enforces: growth accrues only while watered and below the weed stall.
// Questions 5, 6 and 8 ask the child to predict GrowthSimulator.
// ---------------------------------------------------------------------------
quiz.id = "seed-to-harvest";
quiz.title = "From Seed to Harvest";
quiz.displayOrder = 2;

quiz.lessonPages = new[]
{
    "Every plant grows in four steps: seed, sprout, leafy plant, and ripe. " +
    "Watch your plot and you will see all four.",

    "A seed is asleep. Water and warm soil wake it up. A small sprout pushes " +
    "out of the ground and opens its first leaves.",

    "A plant only grows while it has water and no weeds. Dry soil or too many " +
    "weeds make it stop and wait for you.",

    "When the food is ripe it is ready to pick. Pick it gently. On some " +
    "plants, picking the ripe food helps new food grow."
};

quiz.questions = new List<QuizQuestion>
{
    Q("s-first", "What comes first when a plant grows?",
        new[] { "A seed", "A ripe fruit", "Many leaves" }, 0,
        "Every plant begins as a seed. The seed grows into a sprout."),

    Q("s-wake", "What wakes a sleeping seed up?",
        new[] { "A loud noise", "Cold ice", "Water and warm soil" }, 2,
        "A seed wakes up when the soil is warm and you give it water."),

    Q("s-sprout", "What is a sprout?",
        new[] { "A weed", "A baby plant with new leaves", "A ripe fruit" }, 1,
        "A sprout is a baby plant. Its first small leaves have opened."),

    Q("s-leaves", "What do the leaves do for the plant?",
        new[] { "They make food from sunlight", "They hold the water", "They keep the weeds away" }, 0,
        "Leaves catch sunlight and turn it into food for the plant."),

    Q("s-dry", "Your plant is dry. Does it keep growing?",
        new[] { "Yes, it grows faster", "Yes, it grows the same", "No, it waits for water" }, 2,
        "A plant only grows while it has water. Dry soil makes it wait."),

    Q("s-weeds", "Too many weeds are growing in your plot. What happens?",
        new[] { "The plant grows faster", "The plant stops growing", "Nothing changes" }, 1,
        "Weeds take the water and the food. Your plant stops growing."),

    Q("s-pick", "What should you do with ripe food in your garden?",
        new[] { "Leave it on the plant", "Pull the whole plant out", "Pick it gently" }, 2,
        "Pick ripe food gently. On some plants, more food then grows."),

    Q("s-care", "You watered and weeded your plot today. What happens next?",
        new[] { "Your plant keeps growing", "Your plant stops", "Your plant turns into a weed" }, 0,
        "Watering and weeding are what let a plant keep growing.")
};
```

---

## 7. What three lessons do to the economy and the badges

Neither is a blocker; both are one line for whoever balances next.

- **Coins.** `RewardCalculator.ForQuiz` pays one coin a correct answer on the
  first completion, so three lessons are up to **24 coins** where one was up to
  8. A harvest pays 5. Retakes pay points only, so the ceiling does not move
  again. Nothing is bought with coins yet, so nothing is broken — but if a shop
  is ever added, this is the number that funds its first purchase.
- **Badges.** `AchievementContent.cs` awards its lesson badge at
  `LessonRead >= 1`, so the badge is unchanged and still earnable on lesson 1.
  Three lessons make a *second* tier possible ("read all three") at the cost of
  one row in the catalogue — and the catalogue is at exactly ten with no
  `ScrollRect`, so that is a backlog item, not a content edit.
- **Alpha/Beta evidence.** Three lessons of eight questions is 24 authored
  questions, which is a real answer to "is there enough content for a two-week
  deployment with 25 students" — the question NEXT_TASKS.md raises against a
  single quiz.

---

## 8. How to know it worked, with 25 students and 5 teachers

The content has its own measures, separate from the interface's:

| Question | Measure |
|---|---|
| Is it readable? | Per-question correct rate across the 25. A question under about 40% correct is a *wording* failure before it is a knowledge failure — read it aloud to one child and watch. |
| Is it too easy? | A question over about 95% correct teaches nothing; it is a warm-up, and there should be at most one per quiz. |
| Does the child come back? | Share of children who open a **second** lesson without being told to. This is the picker's own measure and the reason it exists. |
| Are the facts right? | The 5-teacher questionnaire gets §4's table as an appendix, one row a line, agree / disagree / comment. Disagreement on a hedged row means the hedge was not visible to a teacher either, and the string changes. |
| Does the lesson explain the game? | Ask the child, after lesson 3: *"your plant did not grow last night — why?"* A child who answers "it was dry" or "it had weeds" has learned the thing the software exists to teach. |

ISO/IEC 25010, in the words the rubric uses: **functional appropriateness** (the
content teaches the gardening the software simulates), **functional
correctness** (the facts survive a teacher's reading), and **learnability**
(a child can complete a lesson without an adult reading it to them).
