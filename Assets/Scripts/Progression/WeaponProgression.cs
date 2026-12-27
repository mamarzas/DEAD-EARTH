using System;
using System.Collections.Generic;
using UnityEngine;
using DeadEarth.Combat;

namespace DeadEarth.Progression
{
    /// <summary>
    /// Single source of truth for campaign weapon unlocks and the selected primary weapon.
    /// New WeaponDefinition assets join this catalog automatically through Resources/Weapons.
    /// </summary>
    public static class WeaponProgression
    {
        private const string StarterSidearmId = "K9";

        public static WeaponDefinition[] GetCatalog()
        {
            WeaponDefinition[] weapons = Resources.LoadAll<WeaponDefinition>("Weapons");
            if (weapons == null) return Array.Empty<WeaponDefinition>();

            Array.Sort(weapons, (a, b) =>
            {
                if (a == null) return b == null ? 0 : 1;
                if (b == null) return -1;
                int slot = a.Slot.CompareTo(b.Slot);
                if (slot != 0) return slot;
                int tier = a.ProgressionTier.CompareTo(b.ProgressionTier);
                return tier != 0 ? tier : string.Compare(a.Id, b.Id, StringComparison.Ordinal);
            });
            return weapons;
        }

        public static WeaponDefinition Find(string weaponId)
        {
            if (string.IsNullOrWhiteSpace(weaponId)) return null;
            WeaponDefinition[] catalog = GetCatalog();
            for (int i = 0; i < catalog.Length; i++)
                if (catalog[i] != null && string.Equals(catalog[i].Id, weaponId, StringComparison.Ordinal))
                    return catalog[i];
            return null;
        }

        public static bool IsUnlocked(WeaponDefinition weapon, AdventureSaveData save)
        {
            if (weapon == null || save == null) return false;
            if (string.IsNullOrWhiteSpace(weapon.UnlockAfterMissionId)) return true;
            return Contains(save.unlockedWeaponIds, weapon.Id);
        }

        public static bool IsMissionCompleted(string missionId, AdventureSaveData save)
        {
            return save != null && Contains(save.completedCampaignMissionIds, missionId);
        }

        public static void ResetForNewCampaign(AdventureSaveData save)
        {
            if (save == null) return;
            save.completedCampaignMissionIds = Array.Empty<string>();
            save.unlockedWeaponIds = Array.Empty<string>();
            save.selectedPrimaryWeaponId = "AR4";

            WeaponDefinition[] catalog = GetCatalog();
            for (int i = 0; i < catalog.Length; i++)
            {
                WeaponDefinition weapon = catalog[i];
                if (weapon != null && string.IsNullOrWhiteSpace(weapon.UnlockAfterMissionId))
                    AddUnique(ref save.unlockedWeaponIds, weapon.Id);
            }

            // Keep a safe starter sidearm available even while a project is still adding
            // its first weapon assets or before optional content has been imported.
            if (!Contains(save.unlockedWeaponIds, StarterSidearmId))
                AddUnique(ref save.unlockedWeaponIds, StarterSidearmId);
        }

        /// <summary>Records a completed mission and unlocks every weapon asset gated by it.</summary>
        public static WeaponDefinition[] CompleteMission(string missionId, AdventureSaveData save)
        {
            if (save == null || string.IsNullOrWhiteSpace(missionId))
                return Array.Empty<WeaponDefinition>();

            AddUnique(ref save.completedCampaignMissionIds, missionId);
            var newlyUnlocked = new List<WeaponDefinition>();
            WeaponDefinition[] catalog = GetCatalog();
            for (int i = 0; i < catalog.Length; i++)
            {
                WeaponDefinition weapon = catalog[i];
                if (weapon == null || !string.Equals(weapon.UnlockAfterMissionId, missionId, StringComparison.Ordinal))
                    continue;

                if (AddUnique(ref save.unlockedWeaponIds, weapon.Id))
                    newlyUnlocked.Add(weapon);
            }
            // A newly unlocked primary with a higher tier becomes the selected field rifle.
            // Sidearms and same-tier alternatives remain available to choose manually.
            WeaponDefinition selected = Find(save.selectedPrimaryWeaponId);
            int selectedTier = selected != null && selected.Slot == WeaponSlot.Primary &&
                IsUnlocked(selected,save) ? selected.ProgressionTier : -1;
            WeaponDefinition upgrade = null;
            for (int i = 0; i < newlyUnlocked.Count; i++)
            {
                WeaponDefinition candidate = newlyUnlocked[i];
                if (candidate.Slot == WeaponSlot.Primary && candidate.ProgressionTier > selectedTier &&
                    (upgrade == null || candidate.ProgressionTier > upgrade.ProgressionTier))
                    upgrade = candidate;
            }
            if (upgrade != null) save.selectedPrimaryWeaponId = upgrade.Id;
            return newlyUnlocked.ToArray();
        }

        public static WeaponDefinition GetSelectedPrimary(AdventureSaveData save, WeaponDefinition fallback)
        {
            if (save == null) return null;

            WeaponDefinition selected = Find(save.selectedPrimaryWeaponId);
            if (selected != null && selected.Slot == WeaponSlot.Primary && IsUnlocked(selected, save))
                return selected;

            if (fallback != null && fallback.Slot == WeaponSlot.Primary && IsUnlocked(fallback, save))
                return fallback;

            WeaponDefinition[] catalog = GetCatalog();
            for (int i = 0; i < catalog.Length; i++)
            {
                WeaponDefinition weapon = catalog[i];
                if (weapon != null && weapon.Slot == WeaponSlot.Primary && IsUnlocked(weapon, save))
                    return weapon;
            }
            return null;
        }

        public static bool TrySelectPrimary(string weaponId, AdventureSaveData save)
        {
            if (save == null) return false;
            WeaponDefinition weapon = Find(weaponId);
            if (weapon == null || weapon.Slot != WeaponSlot.Primary || !IsUnlocked(weapon, save))
                return false;

            save.selectedPrimaryWeaponId = weapon.Id;
            AdventureSaveSystem.SaveCurrentImmediate();
            return true;
        }

        public static int CompareMissionIds(string first, string second)
        {
            int firstOrder = MissionOrder(first);
            int secondOrder = MissionOrder(second);
            int order = firstOrder.CompareTo(secondOrder);
            return order != 0 ? order : string.CompareOrdinal(first, second);
        }

        private static int MissionOrder(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return int.MaxValue;
            int separator = id.IndexOf('-');
            if (separator <= 0 || separator >= id.Length - 1) return int.MaxValue;
            if (!int.TryParse(id.Substring(0, separator), out int chapter) ||
                !int.TryParse(id.Substring(separator + 1), out int mission) || chapter < 0 || mission < 0)
                return int.MaxValue;
            return chapter * 1000 + mission;
        }

        public static WeaponDefinition GetNextPrimaryUnlock(AdventureSaveData save)
        {
            if (save == null) return null;
            WeaponDefinition[] catalog = GetCatalog();
            WeaponDefinition next = null;
            for (int i = 0; i < catalog.Length; i++)
            {
                WeaponDefinition weapon = catalog[i];
                if (weapon == null || weapon.Slot != WeaponSlot.Primary ||
                    IsUnlocked(weapon, save) || string.IsNullOrWhiteSpace(weapon.UnlockAfterMissionId))
                    continue;

                if (next == null ||
                    CompareMissionIds(weapon.UnlockAfterMissionId,next.UnlockAfterMissionId) < 0 ||
                    (weapon.UnlockAfterMissionId == next.UnlockAfterMissionId &&
                     weapon.ProgressionTier < next.ProgressionTier))
                    next = weapon;
            }
            return next;
        }

        private static bool Contains(string[] values, string value)
        {
            if (values == null || string.IsNullOrWhiteSpace(value)) return false;
            for (int i = 0; i < values.Length; i++)
                if (string.Equals(values[i], value, StringComparison.Ordinal)) return true;
            return false;
        }

        private static bool AddUnique(ref string[] values, string value)
        {
            if (string.IsNullOrWhiteSpace(value) || Contains(values, value)) return false;
            values = values ?? Array.Empty<string>();
            var updated = new string[values.Length + 1];
            Array.Copy(values, updated, values.Length);
            updated[updated.Length - 1] = value;
            values = updated;
            return true;
        }
    }
}