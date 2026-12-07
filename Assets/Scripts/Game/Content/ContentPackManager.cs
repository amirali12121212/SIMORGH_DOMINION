using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using SimorghDominion.Game.Data;

namespace SimorghDominion.Game
{
    /// <summary>
    /// Validates the content pack manifest at boot and loads the manifest's
    /// version for the save system.
    ///
    /// What this does NOT do: download or install updates. Content updates
    /// ship as APK releases (never via in-engine download); this class only
    /// verifies that what is in Resources/Game/Content is the pack the
    /// manifest claims it is. If anything is corrupt or mismatched, the game
    /// refuses to proceed and falls back to a fresh state instead of running
    /// with unknown content.
    /// </summary>
    public static class ContentPackManager
    {
        /// <summary>Manifest parsed at boot. Null if the pack is unreadable.</summary>
        public static ContentPackManifest Manifest { get; private set; }

        /// <summary>True only if the manifest is present, well-formed and every checksum matches.</summary>
        public static bool IsValid { get; private set; }

        /// <summary>Why the pack is invalid (empty string if valid).</summary>
        public static string InvalidReason { get; private set; }

        public static bool LoadAndValidate()
        {
            Manifest = null;
            IsValid = false;
            InvalidReason = "";

            TextAsset asset = null;
            try
            {
                asset = Resources.Load<TextAsset>("Game/Content/manifest");
            }
            catch (Exception e)
            {
                InvalidReason = $"failed to load manifest: {e.Message}";
                Debug.LogError($"[ContentPackManager] {InvalidReason}");
                return false;
            }

            if (asset == null)
            {
                InvalidReason = "manifest.json is missing from Resources/Game/Content";
                Debug.LogError($"[ContentPackManager] {InvalidReason}");
                return false;
            }

            try
            {
                Manifest = JsonUtility.FromJson<ContentPackManifest>(asset.text);
            }
            catch (Exception e)
            {
                InvalidReason = $"manifest.json is not valid JSON: {e.Message}";
                Debug.LogError($"[ContentPackManager] {InvalidReason}");
                return false;
            }

            if (Manifest == null || Manifest.version < 1 || string.IsNullOrWhiteSpace(Manifest.minGameVersion))
            {
                InvalidReason = "manifest is missing required fields (version/minGameVersion)";
                Debug.LogError($"[ContentPackManager] {InvalidReason}");
                return false;
            }

            // Checksum verification for every section listed in the manifest.
            foreach (var section in Manifest.sections)
            {
                var text = Resources.Load<TextAsset>($"Game/Content/{section}");
                if (text == null)
                {
                    InvalidReason = $"section '{section}' is missing from Resources/Game/Content";
                    Debug.LogError($"[ContentPackManager] {InvalidReason}");
                    return false;
                }
                var actual = Sha256Hex(text.bytes);
                var expected = Manifest.GetChecksum(section);
                if (string.IsNullOrWhiteSpace(expected))
                {
                    InvalidReason = $"section '{section}' has no checksum in the manifest";
                    Debug.LogError($"[ContentPackManager] {InvalidReason}");
                    return false;
                }
                if (actual != expected)
                {
                    InvalidReason = $"checksum mismatch for section '{section}'";
                    Debug.LogError($"[ContentPackManager] {InvalidReason}");
                    return false;
                }
            }

            IsValid = true;
            InvalidReason = "";
            Debug.Log($"[ContentPackManager] Content pack v{Manifest.version} validated.");
            return true;
        }

        private static string Sha256Hex(byte[] bytes)
        {
            using (var sha = SHA256.Create())
            {
                var hash = sha.ComputeHash(bytes);
                return BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
            }
        }
    }
}
