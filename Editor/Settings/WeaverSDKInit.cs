using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEngine;
using AddressableReferencer.Editor.Settings;
using UnityEditor.PackageManager;
using System.IO;

namespace WeaverSDK.Editor.Settings
{

    [InitializeOnLoad]
    public class WeaverSDKInit : ScriptableObject
    {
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

    }
}
