using AddressableReferencer.Editor.Settings;
using Newtonsoft.Json.Linq;
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEditor.PackageManager;
using UnityEngine;
using UnityEngine.Networking;

namespace WeaverSDK.Editor.Settings
{

    [InitializeOnLoad]
    public class WeaverSDKInit : ScriptableObject
    {

        [Serializable]
        private class PackageVersionInfo
        {
            public string version;
        }

        // private const string m_WeaverEditorInitializedBoolName = nameof(m_WeaverEditorInitializedBoolName);
#if ADDRESSABLES
        public static AddressableAssetSettings AddressableSettings
        {
            get { return AddressableAssetSettingsDefaultObject.Settings; }
        }
#endif

        static WeaverSDKInit()
        {
            var settings = WeaverSDKSettings.Instance;
            InstallCICDBuildScript();

#if ADDRESSABLES
            CreateDefaultGroup();
            CreateAddressableProfiles();
#endif

            EditorApplication.delayCall += () =>
            {
                Update(settings);
            };

        }

        public static void Update(WeaverSDKSettings settings)
        {

            if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            if (!EditorPrefs.GetBool("WeaverSDKAutomaticUpdateInitialized"))
            {
                settings.AutomaticPackageUpdate = EditorUtility.DisplayDialog("WeaverSDK - Automatic Update", "Do you want to enable automatic updates for WeaverSDK? (Only applies from Git source)\n\nThis can later be changed in the WeaverSDKSettigns at Assets/WorldWeaverData", "Yes", "No");
                EditorPrefs.SetBool("WeaverSDKAutomaticUpdateInitialized", true);
                EditorUtility.SetDirty(settings);
                AssetDatabase.SaveAssets();
            }

            if (!settings.AutomaticPackageUpdate)
                return;

            if (SessionState.GetBool("WeaverSDKUpdateChecked", false)) return;
            SessionState.SetBool("WeaverSDKUpdateChecked", true);

            var info = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(WeaverSDKInit).Assembly);
            if (info == null || info.source != PackageSource.Git || info.git == null)
                return;

            var revision = string.IsNullOrEmpty(info.git.revision) ? "main" : info.git.revision;
            if (!TryFetchGitVersion(info.repository.url, out var gitVersion, info.git.revision))
                return;

            if (!System.Version.TryParse(info.version, out var local) || !System.Version.TryParse(gitVersion, out var remote) || remote <= local)
                return;

            var url = string.IsNullOrEmpty(info.git.revision) ? $"{info.repository.url}.git" : $"{info.repository.url}.git#{info.git.revision}";

            Debug.Log($"{info.name} has a new version available. Installing version {gitVersion} from {url}");

            Client.Add(url);

        }


        public static void InstallCICDBuildScript()
        {

        }

#if ADDRESSABLES

        public static void CreateAddressableProfiles()
        {
            if (!AddressableSettings) return;
             
            AddressableSettings.profileSettings.AddProfile("CICD", AddressableSettings.profileSettings.GetProfileId("Default"));
            AddressableSettings.profileSettings.AddProfile("Development", AddressableSettings.profileSettings.GetProfileId("Default"));
            AddressableSettings.profileSettings.AddProfile("Local Testing", AddressableSettings.profileSettings.GetProfileId("Default"));

            if (AddressableSettings.activeProfileId.Equals(AddressableSettings.profileSettings.GetProfileId("Default")))
                AddressableSettings.activeProfileId = AddressableSettings.profileSettings.GetProfileId("Development");
        }

        public static void CreateDefaultGroup()
        {
            var defaultGroup = AddressableSettings.FindGroup(g => g.Name == $"WeaverSDK Default Group (Placeholder, do not use)");

            if (defaultGroup != null)
                return; 

            defaultGroup = AddressableSettings.CreateGroup("WeaverSDK Default Group (Placeholder, do not use)", true, false, true, null);
        }
#endif


        public static bool TryFetchGitVersion(string gitUrl, out string version, string branch = "main")
        {
            try
            {
                var packageUrl = $"{gitUrl.Replace("github.com", "raw.githubusercontent.com")}/{branch}/package.json";
                var request = UnityWebRequest.Get(packageUrl);
                var r = request.SendWebRequest();
                while (!r.isDone) { }

#if UNITY_2020_3_OR_NEWER
                if (request.result == UnityWebRequest.Result.ConnectionError || request.result == UnityWebRequest.Result.ProtocolError)
                {
                    version = null;
                    return false;
                }
#else
                if (request.isHttpError || request.isNetworkError) {
                    version = null;
                    return false;
                }
#endif

                var info = JsonUtility.FromJson<PackageVersionInfo>(request.downloadHandler.text);
                version = info.version;

                if (info == null || string.IsNullOrEmpty(info.version))
                    return false;

                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Failed to fetch version from \"{gitUrl}\". Exception: {e}");
                version = null;
                return false;
            }
        }

    }
}
