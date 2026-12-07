using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SimorghDominion.Core
{
    /// <summary>
    /// A single purchase record in the local journal.
    /// Stores no financial or personal data — only the SDK's order/token ids.
    /// </summary>
    [Serializable]
    public class PurchaseJournalEntry
    {
        public string OrderId;
        public string PurchaseToken;
        public string ProductId;
        /// <summary>Purchased | Granted | Consumed</summary>
        public string State = "Purchased";
        public bool GrantedToSave;
        public string GrantedAtUtc;
        public string ConsumedAtUtc;
        /// <summary>Crystal amount granted for this entry (0 for non-crystal products).</summary>
        public long GrantedCrystals;
        /// <summary>Product type at grant time: "Consumable" | "NonConsumable".</summary>
        public string GrantedType = "";
    }

    /// <summary>
    /// Idempotent purchase journal — the local, authoritative record of
    /// SDK purchases. Prevents duplicate crystal grants on double clicks,
    /// duplicate SDK callbacks, or app restart after crash.
    /// </summary>
    [Serializable]
    public class PurchaseJournal
    {
        public int Version = 1;
        public List<PurchaseJournalEntry> Entries = new List<PurchaseJournalEntry>();

        private const string FileName = "purchase_journal.json";

        /// <summary>Test hook: overrides the journal path (unit tests).</summary>
        internal static string FilePathOverride;

        public static string FilePath =>
            FilePathOverride ?? Path.Combine(Application.persistentDataPath, FileName);

        public static PurchaseJournal Load()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    var json = File.ReadAllText(FilePath);
                    var journal = JsonUtility.FromJson<PurchaseJournal>(json);
                    if (journal != null && journal.Entries != null) return journal;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Purchase journal load failed ({e.Message}). Starting fresh.");
            }
            return new PurchaseJournal();
        }

        private static void Save(PurchaseJournal journal)
        {
            try
            {
                var json = JsonUtility.ToJson(journal, prettyPrint: true);
                // Atomic write: temp file + replace — a crash mid-write cannot
                // leave a half-written journal.
                var tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, json);
                try
                {
                    File.Replace(tmp, FilePath, null);
                }
                catch (Exception)
                {
                    File.Copy(tmp, FilePath, true);
                    File.Delete(tmp);
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"Purchase journal save failed: {e.Message}");
            }
        }

        // ---- Lookup ----------------------------------------------------

        public static PurchaseJournalEntry FindByOrderId(PurchaseJournal journal, string orderId)
        {
            if (string.IsNullOrEmpty(orderId)) return null;
            foreach (var e in journal.Entries)
                if (e.OrderId == orderId) return e;
            return null;
        }

        public static PurchaseJournalEntry FindByToken(PurchaseJournal journal, string purchaseToken)
        {
            if (string.IsNullOrEmpty(purchaseToken)) return null;
            foreach (var e in journal.Entries)
                if (e.PurchaseToken == purchaseToken) return e;
            return null;
        }

        // ---- Record / update -------------------------------------------

        /// <summary>
        /// Records a new purchase. Idempotent: if this order is already recorded,
        /// the existing entry is returned and no duplicate is created.
        /// </summary>
        public static PurchaseJournalEntry Record(PurchaseJournal journal, string orderId, string token, string productId)
        {
            var existing = FindByOrderId(journal, orderId);
            if (existing != null)
            {
                // Keep the newest tokens/product id, but do not duplicate.
                existing.PurchaseToken = string.IsNullOrEmpty(token) ? existing.PurchaseToken : token;
                existing.ProductId = string.IsNullOrEmpty(productId) ? existing.ProductId : productId;
                Save(journal);
                return existing;
            }

            var entry = new PurchaseJournalEntry
            {
                OrderId = orderId,
                PurchaseToken = token,
                ProductId = productId,
                State = "Purchased",
                GrantedToSave = false,
                GrantedAtUtc = "",
                ConsumedAtUtc = ""
            };
            journal.Entries.Add(entry);
            Save(journal);
            return entry;
        }

        /// <summary>
        /// Marks the purchase as granted. Idempotent — calling twice is a no-op
        /// and the returned flag reports whether it actually flipped the state.
        /// </summary>
        public static bool MarkGranted(PurchaseJournal journal, PurchaseJournalEntry entry)
        {
            if (entry == null) return false;
            if (entry.GrantedToSave) return false; // already granted — do not double-grant
            entry.GrantedToSave = true;
            entry.State = "Granted";
            entry.GrantedAtUtc = DateTime.UtcNow.ToString("O");
            Save(journal);
            return true;
        }

        /// <summary>Marks a purchase as consumed. Idempotent.</summary>
        public static void MarkConsumed(PurchaseJournal journal, PurchaseJournalEntry entry)
        {
            if (entry == null) return;
            if (entry.State == "Consumed") return;
            entry.State = "Consumed";
            entry.ConsumedAtUtc = DateTime.UtcNow.ToString("O");
            Save(journal);
        }

        /// <summary>
        /// Returns entries that were granted but never consumed — safe to retry
        /// the Consume call on next app start.
        /// </summary>
        public static List<PurchaseJournalEntry> GetUnconsumed(PurchaseJournal journal)
        {
            var list = new List<PurchaseJournalEntry>();
            foreach (var e in journal.Entries)
            {
                if (e.GrantedToSave && e.State != "Consumed")
                    list.Add(e);
            }
            return list;
        }
    }
}
