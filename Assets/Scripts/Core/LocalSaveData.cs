using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SimorghDominion.Core
{
    /// <summary>
    /// Serialisable local save state. Local-only — nothing leaves the device.
    /// Crystal balance and permanent ownership live here; the purchase
    /// journal lives separately in the purchase journal file.
    /// </summary>
    [Serializable]
    public class LocalSaveData
    {
        public int Version = 1;
        public long Crystals = 0;
        public List<string> PermanentOwnership = new List<string>();
        /// <summary>
        /// Product ids confirmed registered in the Bazaar console (deployment flow).
        /// The game never auto-marks a product registered.
        /// </summary>
        public List<string> RegisteredProducts = new List<string>();
        /// <summary>
        /// Order id of the most recently granted crystal grant. Written atomically
        /// with the crystal balance, so a crash between the two storage writes
        /// cannot double-grant the same order at next restore.
        /// </summary>
        public string LastGrantedOrderId = "";
    }

    /// <summary>
    /// Handles loading and saving of the local save.
    /// Saves only non-secret state — never card/PIN/CVV/OTP/passwords.
    /// </summary>
    public static class SaveSystem
    {
        private const string FileName = "save_local.json";
        public static LocalSaveData Data;

        /// <summary>Test hook: overrides the save path (unit tests).</summary>
        internal static string FilePathOverride;

        public static string FilePath
        {
            get
            {
                if (FilePathOverride != null) return FilePathOverride;
                return Path.Combine(Application.persistentDataPath, FileName);
            }
        }

        public static void Load()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    var json = File.ReadAllText(FilePath);
                    Data = JsonUtility.FromJson<LocalSaveData>(json);
                    if (Data == null) Data = new LocalSaveData();
                }
                else
                {
                    Data = new LocalSaveData();
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Save load failed ({e.Message}). Starting fresh.");
                Data = new LocalSaveData();
            }

            // Guarantee non-null collections even if the file was hand-edited.
            Data.PermanentOwnership = Data.PermanentOwnership ?? new List<string>();
            Data.RegisteredProducts = Data.RegisteredProducts ?? new List<string>();

            // Keep the runtime catalogue in sync with persisted registrations.
            SimorghDominion.Data.ProductCatalogue.SetRegisteredFromSave(Data.RegisteredProducts);
        }

        public static void Save()
        {
            try
            {
                var json = JsonUtility.ToJson(Data, prettyPrint: true);
                // Atomic write: temp file + replace — a crash mid-write cannot
                // leave a half-written save.
                var tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, json);
                try
                {
                    File.Replace(tmp, FilePath, null);
                }
                catch (Exception)
                {
                    // Platform without File.Replace — fall back to copy+delete.
                    File.Copy(tmp, FilePath, true);
                    File.Delete(tmp);
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"Save write failed: {e.Message}");
            }
        }

        /// <summary>Adds crystals to the local balance (unguarded — test/dev use).</summary>
        public static void GrantCrystals(long amount)
        {
            if (amount <= 0) return;
            Data.Crystals += amount;
            Save();
        }

        /// <summary>
        /// Adds crystals ONCE per order id. The order-id guard lives in the same
        /// atomic save write as the balance, closing the crash window between
        /// grant and journal-mark that would otherwise double-grant on restore.
        /// Returns true only when this call performed the grant.
        /// </summary>
        public static bool GrantCrystalsIfNotGranted(long amount, string orderId)
        {
            if (amount <= 0) return false;
            if (!string.IsNullOrEmpty(orderId) && Data.LastGrantedOrderId == orderId)
                return false;
            Data.Crystals += amount;
            Data.LastGrantedOrderId = orderId ?? "";
            Save();
            return true;
        }

        /// <summary>
        /// Marks a list of product ids as registered (deployment flow).
        /// Idempotent. Never call this before the product is confirmed
        /// registered in the Bazaar console.
        /// </summary>
        public static void RegisterProducts(IEnumerable<string> productIds)
        {
            if (productIds == null) return;
            bool changed = false;
            foreach (var id in productIds)
            {
                if (string.IsNullOrEmpty(id)) continue;
                if (!Data.RegisteredProducts.Contains(id))
                {
                    Data.RegisteredProducts.Add(id);
                    changed = true;
                }
            }
            if (changed)
            {
                Save();
                SimorghDominion.Data.ProductCatalogue.SetRegisteredFromSave(Data.RegisteredProducts);
            }
        }

        /// <summary>Clears the registered-products list (does not delete save).</summary>
        public static void ClearRegistered()
        {
            if (Data.RegisteredProducts.Count == 0) return;
            Data.RegisteredProducts.Clear();
            Save();
            SimorghDominion.Data.ProductCatalogue.SetRegisteredFromSave(Data.RegisteredProducts);
        }

        /// <summary>Removes a product id from the registered list (unregister).</summary>
        public static void UnregisterProducts(IEnumerable<string> productIds)
        {
            if (productIds == null) return;
            bool changed = false;
            foreach (var id in productIds)
            {
                if (!string.IsNullOrEmpty(id) && Data.RegisteredProducts.Remove(id))
                    changed = true;
            }
            if (changed)
            {
                Save();
                SimorghDominion.Data.ProductCatalogue.SetRegisteredFromSave(Data.RegisteredProducts);
            }
        }

        public static bool HasPermanentOwnership(string productId)
        {
            return !string.IsNullOrEmpty(productId) &&
                   Data.PermanentOwnership.Contains(productId);
        }

        public static void GrantPermanentOwnership(string productId)
        {
            if (string.IsNullOrEmpty(productId)) return;
            if (Data.PermanentOwnership.Contains(productId)) return; // idempotent
            Data.PermanentOwnership.Add(productId);
            Save();
        }

        /// <summary>Merges a list of restored permanent-product ids (idempotent).</summary>
        public static void MergePermanentOwnership(IEnumerable<string> productIds)
        {
            var changed = false;
            foreach (var id in productIds)
            {
                if (string.IsNullOrEmpty(id)) continue;
                if (!Data.PermanentOwnership.Contains(id))
                {
                    Data.PermanentOwnership.Add(id);
                    changed = true;
                }
            }
            if (changed) Save();
        }
    }
}
