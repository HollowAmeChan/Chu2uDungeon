using System.IO;
using UnityEngine;

namespace Chu2uDungeon.Persistence
{
    /// <summary>
    /// Enforces physical isolation between Git-tracked project assets and runtime user saves.
    /// Runtime writes are strictly routed to Application.persistentDataPath or WebGL KV storage.
    /// </summary>
    public static class SavePaths
    {
        public const string RootSaveFolderName = "Chu2uSaves";
        public const string CampaignSubfolder = "Campaign";
        public const string SandboxLayoutsSubfolder = "SandboxLayouts";
        public const string BuiltInSandboxPresetsAssetFolder = "Assets/_Project/Data/SandboxPresets";

        public static string GetPersistentSaveRoot()
        {
            string basePath;
            try
            {
                basePath = Application.persistentDataPath;
            }
            catch
            {
                basePath = Path.GetTempPath();
            }

            if (string.IsNullOrWhiteSpace(basePath))
                basePath = Path.GetTempPath();

            return Path.Combine(basePath, RootSaveFolderName);
        }

        public static string GetCampaignSaveDirectory() =>
            Path.Combine(GetPersistentSaveRoot(), CampaignSubfolder);

        public static string GetSandboxLayoutsDirectory() =>
            Path.Combine(GetPersistentSaveRoot(), SandboxLayoutsSubfolder);

        public static ISaveStorageBackend CreateDefaultSandboxLayoutStorage(string webGlNamespace = "Chu2uSave.SandboxLayouts")
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return new WebGlSaveStorage(webGlNamespace);
#else
            return new FileAtomicSaveStorage(GetSandboxLayoutsDirectory());
#endif
        }

        public static ISaveStorageBackend CreateDefaultCampaignStorage(string webGlNamespace = "Chu2uSave.Campaign")
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return new WebGlSaveStorage(webGlNamespace);
#else
            return new FileAtomicSaveStorage(GetCampaignSaveDirectory());
#endif
        }
    }
}
