namespace LGH.Tests
{
    /// <summary>
    /// Save files written by shipped builds, kept as test fixtures.
    /// </summary>
    public static class SaveFixtures
    {
        /// <summary>
        /// A real v2 profile.json, captured 2026-09-15 23:57 +0800 from editor
        /// Play mode on the owner's machine, feature-lesson-picker era 3fb871e,
        /// SchemaVersion 2. Not hand-written. The string below is byte-identical
        /// to the captured file (LF line endings, no BOM, no trailing newline);
        /// SaveMigrationV3Tests pins that with its SHA-256.
        /// </summary>
        public const string V2CapturedProfileJson = @"{
    ""SchemaVersion"": 2,
    ""PlayerName"": ""Gardener"",
    ""CreatedAtUnix"": 1789053033,
    ""LastSavedAtUnix"": 1789487825,
    ""Points"": 1375,
    ""Coins"": 289,
    ""SelectedSeedId"": ""eggplant"",
    ""Stats"": {
        ""Planted"": 69,
        ""Watered"": 53,
        ""Weeded"": 34,
        ""Harvested"": 57,
        ""QuizzesCompleted"": 2,
        ""PerfectQuizzes"": 0,
        ""HarvestedCropIds"": [
            ""tomato"",
            ""okra"",
            ""pechay"",
            ""eggplant""
        ]
    },
    ""Plants"": [
        {
            ""PlotIndex"": 2,
            ""DefinitionId"": ""eggplant"",
            ""StageIndex"": 1,
            ""SecondsIntoStage"": 97662.0,
            ""WaterLevel01"": 0.9983534216880798,
            ""WeedCount"": 0,
            ""SecondsTowardNextWeed"": 36462.0,
            ""LastTickUnix"": 1789487825,
            ""IsHarvestable"": false
        },
        {
            ""PlotIndex"": 3,
            ""DefinitionId"": ""eggplant"",
            ""StageIndex"": 1,
            ""SecondsIntoStage"": 97662.0,
            ""WaterLevel01"": 0.9983441829681396,
            ""WeedCount"": 0,
            ""SecondsTowardNextWeed"": 36462.0,
            ""LastTickUnix"": 1789487825,
            ""IsHarvestable"": false
        },
        {
            ""PlotIndex"": 1,
            ""DefinitionId"": ""eggplant"",
            ""StageIndex"": 1,
            ""SecondsIntoStage"": 97661.0,
            ""WaterLevel01"": 0.9983441829681396,
            ""WeedCount"": 0,
            ""SecondsTowardNextWeed"": 36461.0,
            ""LastTickUnix"": 1789487825,
            ""IsHarvestable"": false
        },
        {
            ""PlotIndex"": 0,
            ""DefinitionId"": ""eggplant"",
            ""StageIndex"": 1,
            ""SecondsIntoStage"": 97661.0,
            ""WaterLevel01"": 0.9983349442481995,
            ""WeedCount"": 0,
            ""SecondsTowardNextWeed"": 36461.0,
            ""LastTickUnix"": 1789487825,
            ""IsHarvestable"": false
        }
    ],
    ""UnlockedAchievementIds"": [
        ""first-seed"",
        ""bookworm"",
        ""green-thumb"",
        ""first-harvest"",
        ""kamatis-king"",
        ""full-basket"",
        ""farmer"",
        ""rich-gardener"",
        ""weed-warrior""
    ],
    ""CompletedLessonIds"": [
        ""garden-basics"",
        ""garden-crops""
    ],
    ""QuizHistory"": [
        {
            ""QuizId"": ""garden-basics"",
            ""CorrectCount"": 4,
            ""QuestionCount"": 8,
            ""CompletedAtUnix"": 1789053182
        },
        {
            ""QuizId"": ""garden-basics"",
            ""CorrectCount"": 7,
            ""QuestionCount"": 8,
            ""CompletedAtUnix"": 1789149808
        }
    ]
}";

        public const string V2CapturedProfileSha256 =
            "09f526e455dfcdf3b198a7d5fdec35a37015b0f05921799b71f78be7da5ac560";


        /// <summary>
        /// A real v3 profile.json, written by the shipped v3 code (SaveData v3
        /// economy) in editor Play mode on the owner's machine, captured
        /// 2026-09-16 03:43 +0800, feature-lesson-picker era 61ffae3 / 9fa89df,
        /// SchemaVersion 3. Not hand-written. Byte-identical to the captured file
        /// (LF line endings, no BOM, no trailing newline); SaveMigrationV4Tests
        /// pins that with its SHA-256.
        /// </summary>
        public const string V3CapturedProfileJson = @"{
    ""SchemaVersion"": 3,
    ""PlayerName"": ""Gardener"",
    ""CreatedAtUnix"": 1789053033,
    ""LastSavedAtUnix"": 1789501418,
    ""Points"": 1395,
    ""Coins"": 89,
    ""SelectedSeedId"": ""pechay"",
    ""Stats"": {
        ""Planted"": 69,
        ""Watered"": 57,
        ""Weeded"": 38,
        ""Harvested"": 57,
        ""QuizzesCompleted"": 2,
        ""PerfectQuizzes"": 0,
        ""CoinsEarned"": 289,
        ""HarvestedCropIds"": [
            ""tomato"",
            ""okra"",
            ""pechay"",
            ""eggplant""
        ]
    },
    ""Plants"": [
        {
            ""PlotIndex"": 2,
            ""DefinitionId"": ""eggplant"",
            ""StageIndex"": 1,
            ""SecondsIntoStage"": 111255.0,
            ""WaterLevel01"": 0.9991399645805359,
            ""WeedCount"": 0,
            ""SecondsTowardNextWeed"": 6855.0,
            ""LastTickUnix"": 1789501418,
            ""IsHarvestable"": false
        },
        {
            ""PlotIndex"": 3,
            ""DefinitionId"": ""eggplant"",
            ""StageIndex"": 1,
            ""SecondsIntoStage"": 111255.0,
            ""WaterLevel01"": 0.9991399645805359,
            ""WeedCount"": 0,
            ""SecondsTowardNextWeed"": 6855.0,
            ""LastTickUnix"": 1789501418,
            ""IsHarvestable"": false
        },
        {
            ""PlotIndex"": 1,
            ""DefinitionId"": ""eggplant"",
            ""StageIndex"": 1,
            ""SecondsIntoStage"": 111254.0,
            ""WaterLevel01"": 0.9991399645805359,
            ""WeedCount"": 0,
            ""SecondsTowardNextWeed"": 6854.0,
            ""LastTickUnix"": 1789501418,
            ""IsHarvestable"": false
        },
        {
            ""PlotIndex"": 0,
            ""DefinitionId"": ""eggplant"",
            ""StageIndex"": 1,
            ""SecondsIntoStage"": 111254.0,
            ""WaterLevel01"": 0.9991399645805359,
            ""WeedCount"": 0,
            ""SecondsTowardNextWeed"": 6854.0,
            ""LastTickUnix"": 1789501418,
            ""IsHarvestable"": false
        }
    ],
    ""UnlockedAchievementIds"": [
        ""first-seed"",
        ""bookworm"",
        ""green-thumb"",
        ""first-harvest"",
        ""kamatis-king"",
        ""full-basket"",
        ""farmer"",
        ""rich-gardener"",
        ""weed-warrior""
    ],
    ""CompletedLessonIds"": [
        ""garden-basics"",
        ""garden-crops""
    ],
    ""QuizHistory"": [
        {
            ""QuizId"": ""garden-basics"",
            ""CorrectCount"": 4,
            ""QuestionCount"": 8,
            ""CompletedAtUnix"": 1789053182
        },
        {
            ""QuizId"": ""garden-basics"",
            ""CorrectCount"": 7,
            ""QuestionCount"": 8,
            ""CompletedAtUnix"": 1789149808
        }
    ],
    ""Basket"": {
        ""Stacks"": []
    },
    ""OwnedTools"": {
        ""ItemIds"": [
            ""glove_t2"",
            ""watering_can_t2"",
            ""basket_t2"",
            ""watering_can_t3""
        ]
    },
    ""Xp"": {
        ""Xp"": 212
    },
    ""LevelAnnounced"": 1
}";

        public const string V3CapturedProfileSha256 =
            "7f1426109929702e665716d68d600695294e91ea572245f4e38af7aaf357f132";
    }
}
