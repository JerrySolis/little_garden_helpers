using System;
using System.Collections.Generic;
using System.Text;

namespace LGH.Core
{
    /// <summary>
    /// How many gardeners a tablet holds and when a child is asked which one
    /// they are. docs/PROFILES.md §2 and §4, docs/UI.md §6.11.
    /// </summary>
    public static class ProfileRoster
    {
        /// <summary>Eight children; the ninth tile is "New gardener" (PROFILES.md §2).</summary>
        public const int MaxProfiles = 8;

        public static bool CanAdd(int count) => count < MaxProfiles;

        /// <summary>The last gardener cannot be removed, so a tablet never goes back to zero.</summary>
        public static bool CanRemove(int count) => count > 1;

        /// <summary>One profile opens directly; two or more always ask (PROFILES.md §4).</summary>
        public static bool AskOnColdStart(int count) => count >= 2;

        /// <summary>
        /// What a cold start does with the profiles on disk, and what teacher
        /// mode does when the open gardener was removed (UI.md §6.11, "Every
        /// way back"). <see cref="AskOnColdStart"/> on the file count, with one
        /// gap closed: a picker whose tiles are all unreadable has no tile that
        /// opens and no close disc, so it creates a gardener instead of asking.
        /// </summary>
        public static ColdStartAction ColdStart(IReadOnlyList<ProfileSummary> sortedProfiles)
        {
            if (ReadableCount(sortedProfiles) == 0) return ColdStartAction.CreateFirst;
            return AskOnColdStart(sortedProfiles.Count) ? ColdStartAction.Ask : ColdStartAction.OpenFirst;
        }

        public static int ReadableCount(IReadOnlyList<ProfileSummary> profiles)
        {
            if (profiles == null) return 0;

            int readable = 0;
            foreach (ProfileSummary profile in profiles)
            {
                if (profile != null && profile.Readable) readable++;
            }
            return readable;
        }

        /// <summary>
        /// Whether teacher mode offers Remove on this tile. An unreadable tile
        /// always can - it opens nothing. A readable one cannot when it is the
        /// last readable gardener, so the tablet never goes back to zero
        /// gardeners that open (UI.md §6.11, "The last gardener cannot be removed").
        /// </summary>
        public static bool CanRemoveGardener(IReadOnlyList<ProfileSummary> profiles, string profileId)
        {
            if (profiles == null) return false;

            foreach (ProfileSummary profile in profiles)
            {
                if (profile == null || profile.ProfileId != profileId) continue;
                return !profile.Readable || CanRemove(ReadableCount(profiles));
            }
            return false;
        }

        /// <summary>Teacher mode's grid: every profile, plus the add tile while there is room.</summary>
        public static int TeacherSlots(int count)
        {
            int shown = Math.Min(Math.Max(count, 0), MaxProfiles);
            return CanAdd(shown) ? shown + 1 : shown;
        }

        /// <summary>
        /// The profile to open while there is no picker screen: the first
        /// readable one in PROFILES.md §4 order, or null if none can be read.
        /// Not "most recently played" - §4 and §8 rule out remembering who
        /// played last on a shared tablet.
        /// </summary>
        public static ProfileSummary OpenWithoutPicker(IReadOnlyList<ProfileSummary> sortedProfiles)
        {
            if (sortedProfiles == null) return null;

            foreach (ProfileSummary profile in sortedProfiles)
            {
                if (profile != null && profile.Readable) return profile;
            }
            return null;
        }
    }

    /// <summary>What a cold start does. docs/UI.md §6.11, "Where it sits in the loop".</summary>
    public enum ColdStartAction
    {
        /// <summary>Nothing on disk opens: create "Gardener" and open it (the zero-profile state).</summary>
        CreateFirst,

        /// <summary>Exactly one profile: open it without asking (PROFILES.md §4).</summary>
        OpenFirst,

        /// <summary>Two or more: show "Who is playing?".</summary>
        Ask
    }

    /// <summary>
    /// A gardener card's Save, as a rule: the name is tidied and must be
    /// valid, and the avatar must be one of the eight. docs/UI.md §6.11.
    /// </summary>
    public static class ProfileEdit
    {
        /// <summary>
        /// Writes the tidied name and the avatar onto the profile. Returns false,
        /// and changes nothing, when the name is not 1-14 allowed characters or
        /// the avatar is not on the list.
        /// </summary>
        public static bool Apply(SaveData profile, string rawName, string avatarId)
        {
            if (profile == null || !ProfileNames.IsValid(rawName)) return false;
            if (AvatarAssignment.IndexOf(avatarId) < 0) return false;

            profile.PlayerName = ProfileNames.Normalize(rawName);
            profile.AvatarId = avatarId;
            return true;
        }
    }

    /// <summary>
    /// A gardener's display name: 1 to 14 characters after tidying.
    /// docs/PROFILES.md §5.
    /// </summary>
    public static class ProfileNames
    {
        public const int MaxLength = 14;

        /// <summary>What a migrated or first profile is called until the teacher renames it.</summary>
        public const string DefaultName = "Gardener";

        /// <summary>Trims, and turns every run of whitespace into one space. Null becomes empty.</summary>
        public static string Normalize(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";

            var builder = new StringBuilder(raw.Length);
            bool pendingSpace = false;
            foreach (char c in raw)
            {
                if (char.IsWhiteSpace(c))
                {
                    pendingSpace = builder.Length > 0;
                    continue;
                }
                if (pendingSpace) builder.Append(' ');
                pendingSpace = false;
                builder.Append(c);
            }
            return builder.ToString();
        }

        /// <summary>
        /// True when the normalised name is 1-14 characters of letters
        /// (ñ and accented vowels included), digits, spaces, periods, hyphens
        /// and apostrophes. An emoji is two UTF-16 surrogates, neither a
        /// letter, so it is rejected - the pack's font would draw it as a box.
        /// </summary>
        public static bool IsValid(string raw)
        {
            string name = Normalize(raw);
            if (name.Length < 1 || name.Length > MaxLength) return false;

            foreach (char c in name)
            {
                if (!IsAllowed(c)) return false;
            }
            return true;
        }

        /// <summary>The normalised name if it is valid, otherwise <see cref="DefaultName"/>.</summary>
        public static string NormalizeOrDefault(string raw) => IsValid(raw) ? Normalize(raw) : DefaultName;

        private static bool IsAllowed(char c) =>
            char.IsLetter(c) || (c >= '0' && c <= '9') || c == ' ' || c == '.' || c == '-' || c == '\'';
    }

    /// <summary>
    /// The eight avatars, in the order they are handed out. Stored on the
    /// profile as the pack sprite name. docs/PROFILES.md §6.
    /// </summary>
    public static class AvatarAssignment
    {
        public static readonly IReadOnlyList<string> List = new[]
        {
            "reward_star",
            "reward_heart",
            "butterfly",
            "icon_water_drop",
            "tool_watering_can",
            "tool_basket",
            "tool_seed_packet",
            "tool_glove"
        };

        /// <summary>The first avatar in list order nobody holds; the list's first if all eight are taken.</summary>
        public static string FirstFree(IEnumerable<string> taken)
        {
            if (taken == null) return List[0];

            var held = new List<string>();
            foreach (string id in taken)
            {
                if (!string.IsNullOrEmpty(id)) held.Add(id);
            }

            foreach (string avatar in List)
            {
                if (!held.Contains(avatar)) return avatar;
            }
            return List[0];
        }

        /// <summary>A stored avatar, or the list entry at the profile's position when it is empty.</summary>
        public static string Resolve(string avatarId, int position)
        {
            if (!string.IsNullOrEmpty(avatarId)) return avatarId;

            int count = List.Count;
            int index = ((position % count) + count) % count;
            return List[index];
        }

        /// <summary>The avatar's place in <see cref="List"/>, or -1 if it is not one of the eight.</summary>
        public static int IndexOf(string avatarId)
        {
            for (int i = 0; i < List.Count; i++)
            {
                if (List[i] == avatarId) return i;
            }
            return -1;
        }

        /// <summary>
        /// The avatars every readable profile except <paramref name="exceptProfileId"/>
        /// shows, each resolved at its position in the sorted list - the same
        /// picture its tile draws. Pass null to count every profile (a new gardener).
        /// </summary>
        public static List<string> TakenByOthers(IReadOnlyList<ProfileSummary> sortedProfiles, string exceptProfileId)
        {
            var taken = new List<string>();
            if (sortedProfiles == null) return taken;

            for (int i = 0; i < sortedProfiles.Count; i++)
            {
                ProfileSummary profile = sortedProfiles[i];
                if (profile == null || !profile.Readable || profile.ProfileId == exceptProfileId) continue;
                taken.Add(Resolve(profile.AvatarId, i));
            }
            return taken;
        }

        /// <summary>How one cell of the gardener card's avatar grid is drawn and what a tap on it does.</summary>
        public static AvatarCell CellFor(string avatarId, string ownAvatarId, IReadOnlyList<string> takenByOthers)
        {
            if (avatarId == ownAvatarId) return AvatarCell.Own;
            if (takenByOthers != null)
            {
                foreach (string taken in takenByOthers)
                {
                    if (taken == avatarId) return AvatarCell.Taken;
                }
            }
            return AvatarCell.Free;
        }
    }

    /// <summary>One avatar cell on the gardener card. docs/UI.md §6.11.</summary>
    public enum AvatarCell
    {
        /// <summary>This gardener's: green, ticked. A tap changes nothing.</summary>
        Own,

        /// <summary>Nobody's: a tap makes it this gardener's.</summary>
        Free,

        /// <summary>Another gardener's: faded and locked. A tap only bounces.</summary>
        Taken
    }

    /// <summary>
    /// What the picker needs to draw one tile, read from a profile file.
    /// An unreadable file still gets a summary, so its tile is drawn and the
    /// file is never silently dropped (PROFILES.md §3).
    /// </summary>
    public sealed class ProfileSummary
    {
        public string FileName = "";
        public string ProfileId = "";
        public bool Readable;
        public string PlayerName = "";
        public string AvatarId = "";
        public long CreatedAtUnix;
        public long LastSavedAtUnix;

        public static ProfileSummary From(string fileName, string profileId, SaveData data)
        {
            var summary = new ProfileSummary { FileName = fileName ?? "", ProfileId = profileId ?? "" };
            if (data == null) return summary;

            summary.Readable = true;
            summary.PlayerName = data.PlayerName ?? "";
            summary.AvatarId = data.AvatarId ?? "";
            summary.CreatedAtUnix = data.CreatedAtUnix;
            summary.LastSavedAtUnix = data.LastSavedAtUnix;
            return summary;
        }
    }

    /// <summary>
    /// PROFILES.md §4: CreatedAtUnix ascending, tie-broken on ProfileId, so
    /// a child's tile never moves. Unreadable files sort after every readable
    /// one, by file name (UI.md §6.11, "A save that will not load").
    /// </summary>
    public static class ProfileOrder
    {
        public static int Compare(ProfileSummary a, ProfileSummary b)
        {
            if (ReferenceEquals(a, b)) return 0;
            if (a == null) return 1;
            if (b == null) return -1;

            if (a.Readable != b.Readable) return a.Readable ? -1 : 1;
            if (!a.Readable) return string.CompareOrdinal(a.FileName, b.FileName);

            int byCreated = a.CreatedAtUnix.CompareTo(b.CreatedAtUnix);
            return byCreated != 0 ? byCreated : string.CompareOrdinal(a.ProfileId, b.ProfileId);
        }
    }

    /// <summary>
    /// Which file on disk is which. Names only; the reading and writing is
    /// FileSaveStore's. docs/PROFILES.md §3.
    /// </summary>
    public static class ProfileFiles
    {
        /// <summary>Under persistentDataPath. The directory is the index; there is no index file.</summary>
        public const string DirectoryName = "profiles";

        /// <summary>The single save every build before v4 wrote, and its backup.</summary>
        public const string LegacyFileName = "profile.json";
        public const string LegacyBackupName = "profile.bak.json";

        /// <summary>Where the legacy pair goes once imported: kept, and never read again.</summary>
        public const string LegacyArchiveName = "profile.legacy.json";
        public const string LegacyArchiveBackupName = "profile.legacy.bak.json";

        /// <summary>
        /// Under profiles/. Teacher mode's Remove moves a profile's files here
        /// and never deletes them (FEATURE_ISSUES D24.2). The scan reads only
        /// profiles/ itself, so nothing here is listed or counts toward eight.
        /// </summary>
        public const string RemovedDirectoryName = "removed";

        public const int IdLength = 32;

        public static string NewId() => Guid.NewGuid().ToString("N");

        /// <summary>32 lowercase hex characters, the shape Guid "N" produces.</summary>
        public static bool IsValidId(string id)
        {
            if (id == null || id.Length != IdLength) return false;

            foreach (char c in id)
            {
                if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f'))) return false;
            }
            return true;
        }

        public static string FileNameFor(string id) => id + ".json";
        public static string BackupNameFor(string id) => id + ".bak.json";
        public static string TempNameFor(string id) => id + ".tmp.json";

        /// <summary>
        /// True only for a live profile file, "&lt;id&gt;.json". Backups and
        /// temp files have a stem of "&lt;id&gt;.bak" / "&lt;id&gt;.tmp", which
        /// is not a valid id, so the scan skips them without a special case.
        /// </summary>
        public static bool TryParseProfileFileName(string fileName, out string id)
        {
            id = null;
            const string extension = ".json";
            if (fileName == null || !fileName.EndsWith(extension, StringComparison.Ordinal)) return false;

            string stem = fileName.Substring(0, fileName.Length - extension.Length);
            if (!IsValidId(stem)) return false;

            id = stem;
            return true;
        }

        /// <summary>
        /// The archive name for a legacy file, never one that already exists:
        /// if a legacy archive is already there (an older build was run again
        /// and wrote a fresh profile.json), the new one gets the time as a suffix.
        /// </summary>
        public static string ArchiveNameFor(string archiveName, bool alreadyTaken, long nowUnix)
        {
            if (!alreadyTaken) return archiveName;

            const string extension = ".json";
            string stem = archiveName.EndsWith(extension, StringComparison.Ordinal)
                ? archiveName.Substring(0, archiveName.Length - extension.Length)
                : archiveName;
            return stem + "-" + nowUnix + extension;
        }
    }

    /// <summary>What to do with a legacy profile.json found at startup.</summary>
    public enum LegacyAction
    {
        /// <summary>No legacy file.</summary>
        None,

        /// <summary>Write it as a new profile, verify, then archive the legacy pair.</summary>
        Import,

        /// <summary>Already imported by a run that stopped before archiving: archive only.</summary>
        ArchiveOnly,

        /// <summary>Unreadable, or the tablet is full: touch nothing, try again next launch.</summary>
        KeepUntouched
    }

    /// <summary>
    /// The one-time move from the single root save to profiles/. The file
    /// operations are FileSaveStore's; every decision is here, with tests.
    /// </summary>
    public static class LegacyMigration
    {
        /// <param name="legacyExists">profile.json is on disk.</param>
        /// <param name="legacy">It, or its backup, parsed; null if neither parses.</param>
        /// <param name="profiles">Every profile file already in profiles/.</param>
        public static LegacyAction Decide(bool legacyExists, SaveData legacy, IReadOnlyList<ProfileSummary> profiles)
        {
            if (!legacyExists) return LegacyAction.None;
            if (legacy == null) return LegacyAction.KeepUntouched;

            int count = 0;
            if (profiles != null)
            {
                foreach (ProfileSummary profile in profiles)
                {
                    if (profile == null) continue;
                    count++;
                    // Import preserves CreatedAtUnix, so a profile carrying the
                    // legacy file's creation second is that file, already
                    // imported. A fresh profile.json written later by an older
                    // build has a creation time of its own and is imported.
                    if (profile.Readable && profile.CreatedAtUnix == legacy.CreatedAtUnix) return LegacyAction.ArchiveOnly;
                }
            }

            return ProfileRoster.CanAdd(count) ? LegacyAction.Import : LegacyAction.KeepUntouched;
        }

        /// <summary>
        /// The legacy save as a v4 profile: migrated, with a fresh ProfileId
        /// and the first avatar nobody on the tablet holds. Name and
        /// CreatedAtUnix come through the migrator unchanged (PROFILES.md §3).
        /// </summary>
        public static SaveData ToProfile(SaveData legacy, IReadOnlyList<ProfileSummary> existing)
        {
            SaveData profile = SaveMigrator.Migrate(legacy);
            if (profile == null) return null;

            profile.ProfileId = ProfileFiles.NewId();

            var taken = new List<string>();
            if (existing != null)
            {
                foreach (ProfileSummary summary in existing)
                {
                    if (summary != null && summary.Readable) taken.Add(summary.AvatarId);
                }
            }
            profile.AvatarId = AvatarAssignment.FirstFree(taken);
            return profile;
        }
    }
}
