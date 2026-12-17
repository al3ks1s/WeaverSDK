using Nomnom.UnityProjectPatcher.Editor;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEngine;
using WeaverSDK.Editor.ModManagement;

namespace WeaverSDK.Editor.Settings
{ 

    public class WeaverSDKSettings : ScriptableObject
    {

#if ADDRESSABLES
        public static AddressableAssetSettings AddressableSettings
        {
            get { return AddressableAssetSettingsDefaultObject.Settings; }
        }
#endif

        public static WeaverSDKSettings Create(string folder, string assetName)
        {
            CreateWorldWeaverDataFolder(folder.Replace("Assets/", ""));

            WeaverSDKSettings settings = CreateInstance<WeaverSDKSettings>();
            string assetPath = $"{folder}/{assetName}.asset";

            if (!string.IsNullOrEmpty(AssetDatabase.AssetPathToGUID(assetPath, AssetPathToGUIDOptions.OnlyExistingAssets)))
                return AssetDatabase.LoadAssetAtPath<WeaverSDKSettings>(assetPath);

            if (string.IsNullOrEmpty(settings.ModFolderAssetPath))
                settings.ModFolderAssetPath = GetModFolderAssetPath();

            AssetDatabase.CreateAsset(settings, assetPath);
            settings = AssetDatabase.LoadAssetAtPath<WeaverSDKSettings>(assetPath);

            AssetDatabase.SaveAssets();

            return settings;
        }

        public static void CreateWorldWeaverDataFolder(string folderName)
        {
            if (!AssetDatabase.IsValidFolder($"Assets/{folderName}"))
                AssetDatabase.CreateFolder("Assets", folderName);
        }
         
        private static WeaverSDKSettings? _instance;
        public static WeaverSDKSettings Instance 
        { 
            get 
            {
                if (_instance != null)
                    return _instance;

                if (!AssetDatabase.AssetPathExists($"Assets/WorldWeaverData/WeaverSDKSettings.asset"))
                    return _instance = WeaverSDKSettings.Create("Assets/WorldWeaverData", "WeaverSDKSettings");

                return _instance = AssetDatabase.LoadAssetAtPath<WeaverSDKSettings>("Assets/WorldWeaverData/WeaverSDKSettings.asset");
            } 
        }

        public static AddressableAssetGroup DefaultGroup
        {
            get
            {
                return AddressableSettings.FindGroup(g => g.Name == $"WeaverSDK Default Group (Placeholder, do not use)");
            }
        }

        // -----------------

        public List<AddressableAssetGroupTemplate> SilksongAddressablesTemplates
        {
            get
            {
                return null;
            }
        }

        private static string GetModFolderAssetPath()
        {
#if UNITY_PROJECT_PATCHER
            //return "Assets/HollowKnightSilksong/Mods";
            return PatcherUtility.GetSettings().ProjectGameModsPath;
#else
            return "Assets/HollowKnightSilksong/Mods"
#endif
        }

        // -----------------

        [Header("WeaverSDK Settings")]

        public bool AutomaticPackageUpdate = false;
        
        [Space(5f)]
        [Header("Mod Management Settings")]

        public string ModFolderAssetPath = ""; // Folder where the mod settings & assets will be held
        public bool BuildAllModAssetsSeparately 
        {
            get
            {
                return !SilksongModSettings.SharedModExists;
            }
        }




    }
}