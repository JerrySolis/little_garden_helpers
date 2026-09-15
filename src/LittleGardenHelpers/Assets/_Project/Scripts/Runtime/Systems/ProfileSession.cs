using System;
using System.Collections.Generic;
using LGH.Core;
using UnityEngine;

namespace LGH.Runtime
{
    /// <summary>
    /// Which gardener is open, and every change to the roster: pick, add,
    /// rename, remove. docs/UI.md §6.11 and docs/PROFILES.md.
    ///
    /// A plain class rather than part of GameManager so the one thing that must
    /// never go wrong - a child's progress written into another child's file, or
    /// a removed gardener brought back by the next autosave - is tested against
    /// real files in a temp directory (ProfileSessionTests). GameManager owns
    /// one and forwards to it.
    ///
    /// The decisions are LGH.Core's (ProfileRoster, ProfileEdit,
    /// AvatarAssignment); the files are FileSaveStore's. This only puts them in
    /// the order that keeps the data safe.
    /// </summary>
    public sealed class ProfileSession
    {
        private readonly FileSaveStore _store;
        private readonly IPlantCatalogue _catalogue;

        public ProfileSession(FileSaveStore store, IPlantCatalogue catalogue)
        {
            _store = store;
            _catalogue = catalogue;
        }

        /// <summary>The open gardener. Null between a cold start that asks and the child's tap.</summary>
        public SaveData Active { get; private set; }

        /// <summary>Raised when <see cref="Active"/> is replaced or unloaded, with the new value (null allowed).</summary>
        public event Action<SaveData> Changed;

        /// <summary>Every profile file, readable or not, in picker order.</summary>
        public List<ProfileSummary> ListProfiles() => _store.ListProfiles();

        /// <summary>
        /// Imports a pre-v4 save, then opens a gardener or leaves
        /// <see cref="Active"/> null for the picker, per ProfileRoster.ColdStart.
        /// Raises nothing: nobody is subscribed this early, and the views read
        /// Active when they wire up.
        /// </summary>
        public ColdStartAction ColdStart(long nowUnix)
        {
            _store.MigrateLegacySave(nowUnix);

            List<ProfileSummary> profiles = _store.ListProfiles();
            ColdStartAction action = ProfileRoster.ColdStart(profiles);

            switch (action)
            {
                case ColdStartAction.OpenFirst:
                    ProfileSummary first = ProfileRoster.OpenWithoutPicker(profiles);
                    Active = first != null ? _store.Load(first.ProfileId) : null;
                    if (Active == null) Active = _store.CreateProfile(ProfileNames.DefaultName, nowUnix, profiles);
                    break;

                case ColdStartAction.CreateFirst:
                    Active = _store.CreateProfile(ProfileNames.DefaultName, nowUnix, profiles);
                    break;

                default:
                    Active = null;
                    return action;
            }

            CatchUp(nowUnix);
            return action;
        }

        /// <summary>
        /// UI.md §6.11, in order: save the outgoing gardener to its own file,
        /// load the new one (with its backup as the fallback), catch its plants
        /// up to now, make it the open one, and say so. Returns false, and
        /// leaves the open gardener as it was, if the file will not load.
        /// </summary>
        public bool Select(string profileId, long nowUnix)
        {
            if (Active != null) _store.Save(Active, nowUnix);

            SaveData next = Active != null && Active.ProfileId == profileId ? Active : _store.Load(profileId);
            if (next == null) return false;

            GrowAll(next, nowUnix);
            Active = next;
            Changed?.Invoke(Active);
            return true;
        }

        /// <summary>Advances every plant of the open gardener to now. Nothing is open: nothing to do.</summary>
        public void CatchUp(long nowUnix)
        {
            if (Active != null) GrowAll(Active, nowUnix);
        }

        /// <summary>Writes the open gardener. False, and nothing written, while nobody is open.</summary>
        public bool Save(long nowUnix) => Active != null && _store.Save(Active, nowUnix);

        /// <summary>
        /// Teacher mode's add. Refuses a full tablet or an invalid name, and
        /// swaps an avatar someone else already shows for the first free one,
        /// so two tiles never share a picture. Does not open the new gardener.
        /// </summary>
        public SaveData Create(string rawName, string avatarId, long nowUnix)
        {
            List<ProfileSummary> profiles = _store.ListProfiles();
            if (!ProfileRoster.CanAdd(profiles.Count) || !ProfileNames.IsValid(rawName)) return null;

            List<string> taken = AvatarAssignment.TakenByOthers(profiles, null);
            if (AvatarAssignment.IndexOf(avatarId) < 0 || taken.Contains(avatarId))
            {
                avatarId = AvatarAssignment.FirstFree(taken);
            }

            return _store.CreateProfile(ProfileNames.Normalize(rawName), avatarId, nowUnix);
        }

        /// <summary>
        /// Teacher mode's rename and avatar change. The open gardener is changed
        /// in memory and then saved - loading its file and saving that instead
        /// would be undone by the next autosave of the stale copy.
        /// </summary>
        public bool Edit(string profileId, string rawName, string avatarId, long nowUnix)
        {
            List<ProfileSummary> profiles = _store.ListProfiles();
            if (AvatarAssignment.TakenByOthers(profiles, profileId).Contains(avatarId)) return false;

            SaveData target = Active != null && Active.ProfileId == profileId ? Active : _store.Load(profileId);
            if (!ProfileEdit.Apply(target, rawName, avatarId)) return false;

            return _store.Save(target, nowUnix);
        }

        /// <summary>
        /// Teacher mode's remove: the files move to profiles/removed/
        /// (D24.2). If this is the open gardener it is saved one last time,
        /// then unloaded before the move - a save after the move would write
        /// profiles/&lt;id&gt;.json straight back. The last gardener that
        /// opens cannot be removed.
        /// </summary>
        public bool Remove(string profileId, long nowUnix)
        {
            if (!ProfileRoster.CanRemoveGardener(_store.ListProfiles(), profileId)) return false;

            if (Active != null && Active.ProfileId == profileId)
            {
                _store.Save(Active, nowUnix);
                Active = null;
                Changed?.Invoke(null);
            }

            return _store.RemoveProfile(profileId, nowUnix);
        }

        private void GrowAll(SaveData profile, long nowUnix)
        {
            foreach (PlantState plant in profile.Plants)
            {
                PlantDefinition definition = _catalogue.Get(plant.DefinitionId);
                if (definition == null)
                {
                    Debug.LogWarning($"[Catalogue] Save references unknown plant '{plant.DefinitionId}'; skipping.");
                    continue;
                }
                GrowthSimulator.Advance(plant, definition, nowUnix);
            }
        }
    }
}
