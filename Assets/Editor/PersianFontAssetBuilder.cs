#if UNITY_EDITOR
using System;
using System.IO;
using System.Net;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace SimorghDominion.Editor
{
    /// <summary>
    /// Downloads the OFL-licensed Vazirmatn release once in the Editor and creates
    /// the dynamic TextMeshPro SDF font used by all Persian scene builders.
    /// The download is editor-time only; the finished game remains offline.
    /// </summary>
    public static class PersianFontAssetBuilder
    {
        private const string FontFolder = "Assets/Fonts";
        private const string FontFilePath = FontFolder + "/Vazirmatn-Regular.ttf";
        private const string LicenseFilePath = FontFolder + "/Vazirmatn-OFL.txt";
        private const string StreamingAssetsFolder = "Assets/StreamingAssets";
        private const string PackagedLicensePath = StreamingAssetsFolder + "/Vazirmatn-OFL.txt";
        private const string FontAssetPath = FontFolder + "/PersianFallback SDF.asset";

        // Pin a tagged upstream release rather than tracking a moving branch.
        private const string UpstreamBase =
            "https://raw.githubusercontent.com/rastikerdar/vazirmatn/v33.003/";
        private const string FontUrl = UpstreamBase + "fonts/ttf/Vazirmatn-Regular.ttf";
        private const string LicenseUrl = UpstreamBase + "OFL.txt";

        private const string PersianGlyphs =
            "ابتثجحخدذرزسشصضطظعغفقکلمنوهیپچژگکۀةءآأإؤئ" +
            "0123456789۰۱۲۳۴۵۶۷۸۹" +
            "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz" +
            ".,:;!?()[]{}<>+-=*/%_@#'\"،؛؟ٔ‌ ‎";

        [MenuItem("Simorgh Dominion/Install Persian Font Asset")]
        public static void InstallFromMenu()
        {
            try
            {
                EnsureFontAsset(true);
                EditorUtility.DisplayDialog(
                    "Persian font ready",
                    "Vazirmatn SDF font asset was created at:\n" + FontAssetPath,
                    "OK");
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                EditorUtility.DisplayDialog(
                    "Persian font setup failed",
                    "The Persian font could not be prepared. Check the Console and internet connection.\n\n" + ex.Message,
                    "OK");
            }
        }

        public static TMP_FontAsset EnsureFontAsset(bool forceRebuild = false)
        {
            EnsureFontFolder();

            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
            if (existing != null && !forceRebuild)
                return existing;

            DownloadIfMissing(FontUrl, FontFilePath);
            DownloadIfMissing(LicenseUrl, LicenseFilePath);

            var license = File.ReadAllText(LicenseFilePath);
            if (license.IndexOf("SIL OPEN FONT LICENSE", StringComparison.OrdinalIgnoreCase) < 0)
                throw new InvalidDataException("The downloaded font license did not match the expected SIL Open Font License.");

            // OFL requires the copyright notice and license to accompany redistributed font software.
            if (!AssetDatabase.IsValidFolder(StreamingAssetsFolder))
                AssetDatabase.CreateFolder("Assets", "StreamingAssets");
            File.Copy(LicenseFilePath, PackagedLicensePath, true);

            AssetDatabase.ImportAsset(FontFilePath, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset(PackagedLicensePath, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
            var sourceFont = AssetDatabase.LoadAssetAtPath<Font>(FontFilePath);
            if (sourceFont == null)
                throw new InvalidOperationException("Unity could not import the downloaded Vazirmatn TTF font.");

            if (existing != null)
                AssetDatabase.DeleteAsset(FontAssetPath);

            var fontAsset = TMP_FontAsset.CreateFontAsset(
                sourceFont,
                90,
                9,
                GlyphRenderMode.SDFAA,
                2048,
                2048,
                AtlasPopulationMode.Dynamic,
                true);

            if (fontAsset == null)
                throw new InvalidOperationException("TextMeshPro could not create an SDF asset from Vazirmatn-Regular.ttf.");

            fontAsset.name = "PersianFallback SDF";
            fontAsset.TryAddCharacters(PersianGlyphs, out var missingCharacters);

            AssetDatabase.CreateAsset(fontAsset, FontAssetPath);

            if (fontAsset.material != null && !AssetDatabase.Contains(fontAsset.material))
                AssetDatabase.AddObjectToAsset(fontAsset.material, FontAssetPath);

            var atlases = fontAsset.atlasTextures;
            if (atlases != null)
            {
                foreach (var atlas in atlases)
                {
                    if (atlas != null && !AssetDatabase.Contains(atlas))
                        AssetDatabase.AddObjectToAsset(atlas, FontAssetPath);
                }
            }

            EditorUtility.SetDirty(fontAsset);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            var saved = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
            if (saved == null)
                throw new InvalidOperationException("The generated TMP font asset could not be reloaded from disk.");

            if (!string.IsNullOrEmpty(missingCharacters))
                Debug.LogWarning("[Simorgh Dominion] Vazirmatn did not include these optional UI glyphs: " + missingCharacters);

            Debug.Log("[Simorgh Dominion] Persian SDF font created. Source: Vazirmatn v33.003 (SIL OFL 1.1).");
            return saved;
        }

        private static void EnsureFontFolder()
        {
            if (!AssetDatabase.IsValidFolder(FontFolder))
                AssetDatabase.CreateFolder("Assets", "Fonts");
        }

        private static void DownloadIfMissing(string url, string path)
        {
            if (File.Exists(path) && new FileInfo(path).Length > 0)
                return;

            try
            {
                using (var client = new TimeoutWebClient())
                {
                    client.Headers[HttpRequestHeader.UserAgent] = "SimorghDominionUnityEditor";
                    client.DownloadFile(url, path);
                }

                if (!File.Exists(path) || new FileInfo(path).Length == 0)
                    throw new IOException("Downloaded file is empty: " + path);
            }
            catch (Exception ex)
            {
                if (File.Exists(path))
                    File.Delete(path);
                throw new InvalidOperationException(
                    "Could not download " + url +
                    ". Connect to GitHub once, or place the official Vazirmatn font and OFL license at the documented paths. " +
                    "The game itself does not need an internet connection.",
                    ex);
            }
        }

        private sealed class TimeoutWebClient : WebClient
        {
            protected override WebRequest GetWebRequest(Uri address)
            {
                var request = base.GetWebRequest(address);
                request.Timeout = 30000;
                var httpRequest = request as HttpWebRequest;
                if (httpRequest != null)
                    httpRequest.ReadWriteTimeout = 30000;
                return request;
            }
        }
    }
}
#endif
