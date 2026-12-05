using AddressableReferencer.Editor.Build;
using AddressableReferencer.Editor.GUI;
using AddressableReferencer.Editor.Settings;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Build;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEngine;
using WeaverSDK.Editor.Settings;

namespace WeaverSDK.Editor.ModManagement
{

    [CreateAssetMenu(fileName = "SilksongModSettings", menuName = "WorldWeaver/Silksong Mod")]
    [Serializable]
    public class SilksongModSettings : ScriptableObject
    {

        public static SilksongModSettings Create(string ModName, string installationPath, string modAuthor, bool sharedMod = false)
        {
            var csProjPath = Path.Combine(installationPath, ModName + ".csproj");

            if (!File.Exists(csProjPath))
            {
                Debug.LogError($"Cannot find {ModName + ".csproj"} in the folder {installationPath}");
                return null;
            }

            var modSetting = CreateInstance<SilksongModSettings>();
            modSetting.ModName = ModName;
            modSetting.ModPath = Path.GetFullPath(installationPath);
            modSetting.ModAuthor = modAuthor;

            string AssetPath = $"{WeaverSDKSettings.Instance.ModFolderAssetPath}/{ModName}/{ModName + ".asset"}";

            if (!AssetDatabase.IsValidFolder($"{WeaverSDKSettings.Instance.ModFolderAssetPath}/{ModName}"))
                AssetDatabase.CreateFolder(WeaverSDKSettings.Instance.ModFolderAssetPath, ModName);

            AssetDatabase.CreateAsset(modSetting, AssetPath);
            AssetDatabase.SaveAssets();

            modSetting.CreateAddressableData();

            if (sharedMod) // Yes, I know. This is very relevant trust me
                modSetting.SharedDependencyMod = sharedMod;

            ModManager.UpdateItems();

            return modSetting;
        }
        public static SilksongModSettings Import(string csProjPath)
        {
            if (!File.Exists(csProjPath))
            {
                Debug.LogError($"Cannot find a csproj file at {csProjPath}");
                return null;
            }

            return Create(Path.GetFileNameWithoutExtension(csProjPath), Path.GetDirectoryName(csProjPath), "Placeholder");
        }
        public static bool SharedModExists
        {
            get
            {
                var mods = AssetDatabase.FindAssets($"t:{typeof(SilksongModSettings)}");

                return mods
                    .Select(m => AssetDatabase.GUIDToAssetPath(m))
                    .Select(m => AssetDatabase.LoadAssetAtPath<SilksongModSettings>(m))
                    .Where(m => m != null)
                    .Any(m => m.SharedDependencyMod);
            }
        }


        public AddressableAssetSettings AddressableSettings
        {
            get { return AddressableAssetSettingsDefaultObject.Settings; }
        }
        public AddressableReferencerSettings ReferencerSettings
        {
            get { return AddressableReferencerDefaultObject.Settings; }
        }



        public enum BuildConfiguration
        {
            Release,
            Debug
        }

        [SerializeField]
        public BuildConfiguration configuration = BuildConfiguration.Debug;

        [SerializeField]
        public string ModPath;

        [SerializeField]
        public string ModName;

        [SerializeField]
        [Tooltip("Avoid editing this field as it is used to properly target the local testing environment.")]
        public string ModAuthor;

        [SerializeField]
        private string m_version = string.Empty;

        [SerializeField]
        [HideInInspector]
        private bool m_SharedDependency;

        public bool SharedDependencyMod
        {
            get { return m_SharedDependency; } 
            set 
            {

                string documentationUrl = "https://google.com";
                if (SharedModExists)
                {
                    if (value == true) 
                    { 
                        if (!EditorUtility.DisplayDialog("Mod Settings", $"Another mod is already flagged as a shared dependency. Please review your asset structure if you want to change the way you build assets. \n\n{documentationUrl}", "Ok.", "Open Documentation"))
                            Application.OpenURL(documentationUrl);
                        return;
                    }
                    if (value == false)
                    {
                        if (!EditorUtility.DisplayDialog("Mod Settings", $"{ModName} will be unselected as a shared dependency. Please review your asset structure if you want to change the way you build assets. \n\n{documentationUrl}", "Ok.", "Open Documentation"))
                            Application.OpenURL(documentationUrl);
                    }
                } 
                else
                {
                    if (!EditorUtility.DisplayDialog("Mod Settings", $"You selected {ModName} as a shared dependency. The asset build strategy will change to build all assets at once. \n\n{documentationUrl}", "Ok.", "Open Documentation"))
                            Application.OpenURL(documentationUrl);

                }

                m_SharedDependency = value;
                if (m_SharedDependency)
                {
                    AddressableSettings.SharedBundleSettings = SharedBundleSettings.DefaultGroup;
                    AddressableAssetGroup SharedGroup = ModGroups.FirstOrDefault();
                    if (SharedGroup == null)
                    {
                        if (!EditorUtility.DisplayDialog("Addressables Default Group", $"No Addressable group was found for {ModName}. Please create one and set it as default so that the monoscript & builtin bundles will be built alongside the dependency mod. \n\n{documentationUrl}", "Ok.", "Open Documentation"))
                            Application.OpenURL(documentationUrl);
                        return;
                    }

                    AddressableSettings.DefaultGroup = SharedGroup;

                    AddressableSettings.MonoScriptBundleNaming = MonoScriptBundleNaming.ProjectName;
                    AddressableSettings.BuiltInBundleNaming = BuiltInBundleNaming.ProjectName;
                
                }
                else
                {
                    AddressableSettings.SharedBundleSettings = SharedBundleSettings.CustomGroup;
                    AddressableSettings.SharedBundleSettingsCustomGroupIndex = 0;
                    AddressableSettings.DefaultGroup = WeaverSDKSettings.DefaultGroup;

                    AddressableSettings.MonoScriptBundleNaming = MonoScriptBundleNaming.Custom;
                    AddressableSettings.BuiltInBundleNaming = BuiltInBundleNaming.Custom;
                }

                ModManager.RefreshItems();
            }
        }

        public string Version {
            get {

                if (m_version.Equals(string.Empty))
                    m_version = GetCsProjProperty("Version");

                return m_version;
            }
        }
        public string SilksongPath
        {
            get
            {
                return GetCsProjProperty("SilksongFolder").Replace("\n", "").Replace("\r", "");
            }
        }
        public bool ValidMod
        {
            get
            {
                return !Version.Equals("Invalid Mod");
            }
        }
        public string AddressableLoadPathVar
        {
            get
            {
                return $"{ModName}.LoadPath";
            }
        }
        public string AddressableBuildPathVar
        {
            get
            {
                return $"{ModName}.BuildPath";
            }
        }
        public string DefaultAddressableLoadPath
        {
            get
            {
                string modPath = $"{ModName}.{ModName}Plugin.{ModName}Path";
                return "{"+ modPath + "}/Assets";
            }
        }
        public List<AddressableAssetGroup> ModGroups
        {
            get
            {
                return AddressableSettings.groups
                    .Where(g => g.HasSchema<ExportCatalogSchema>() && g.HasSchema<BundledAssetGroupSchema>())
                    .Where(g => g.GetSchema<BundledAssetGroupSchema>().BuildPath.GetName(AddressableSettings) == AddressableBuildPathVar)
                    .ToList();
            }
        }

        public void BuildDLL() 
        {
            m_version = GetCsProjProperty("Version");
            DotnetUtils.RunDotnetCommand($"dotnet build -c {Enum.GetName(typeof(BuildConfiguration), configuration)}", ModPath);
        }

        public void BuildAssets()
        {
            if (!WeaverSDKSettings.Instance.BuildAllModAssetsSeparately)
                return;

#if !ADDRESSABLES
            Debug.LogError("Addressables is not available.");
            return;
#else
            if (!AddressablesBuilder.EnableSpecificGroup(AddressableBuildPathVar))
                return;

            AddressablesBuilder.Build();
#endif
        }

        public void OpenIDE()
        {
            var csProjPath = Path.Combine(ModPath, ModName + ".csproj");
            DotnetUtils.OpenIDE(csProjPath);
        }

        public void CreateAddressableData()
        {
#if ADDRESSABLES
            var profileSettings = AddressableAssetSettingsDefaultObject.Settings.profileSettings;

            if (!profileSettings.GetVariableNames().Contains(AddressableBuildPathVar))
                profileSettings.CreateValue(AddressableBuildPathVar, "");

            if (!profileSettings.GetVariableNames().Contains(AddressableLoadPathVar))
                profileSettings.CreateValue(AddressableLoadPathVar, DefaultAddressableLoadPath);

            var cicdProfileId = profileSettings.GetProfileId("CICD");
            var devProfileId = profileSettings.GetProfileId("Development");
            var testingProfileId = profileSettings.GetProfileId("Local Testing");

            profileSettings.SetValue(cicdProfileId, AddressableBuildPathVar, $"Build/{ModName}");
            profileSettings.SetValue(devProfileId, AddressableBuildPathVar, Path.GetFullPath($"{ModPath}/Assets"));
            profileSettings.SetValue(testingProfileId, AddressableBuildPathVar, Path.GetFullPath($"{SilksongPath}/BepInEx/plugins/{ModAuthor}-{ModName}/Assets"));
#endif
        }


        public AddressableAssetGroup CreateAddressableGroup(string groupName, BundledAssetGroupSchema.BundlePackingMode bundleMode = BundledAssetGroupSchema.BundlePackingMode.PackTogether)
        {

            var existingGroup = AddressableSettings.FindGroup(g => g.Name == $"{ModName} - {groupName}");
            if (existingGroup != null)
            {
                // EditorUtility.DisplayDialog("Addressable group creation", "An addressable group with the same name already exists.", "Ok.");
                return existingGroup;
            }

            var group = AddressableSettings.CreateGroup(
                $"{ModName} - {groupName}", 
                false, 
                false, 
                true, 
                new() {
                    ScriptableObject.CreateInstance<BundledAssetGroupSchema>(),
                    ScriptableObject.CreateInstance<ExportCatalogSchema>(),
            });

            var bundleSchema = group.GetSchema<BundledAssetGroupSchema>();
            bundleSchema.BundleMode = bundleMode;
            bundleSchema.BundleNaming = BundledAssetGroupSchema.BundleNamingStyle.NoHash;
            bundleSchema.IncludeAddressInCatalog = true;
            bundleSchema.IncludeGUIDInCatalog = false;
            bundleSchema.IncludeLabelsInCatalog = false;

            bundleSchema.BuildPath.SetVariableByName(AddressableSettings, AddressableBuildPathVar);
            bundleSchema.LoadPath.SetVariableByName(AddressableSettings, AddressableLoadPathVar);

            var exportSchema = group.GetSchema<ExportCatalogSchema>();
            exportSchema.EnableExport = true;
            exportSchema.ExportForBuildTargets = true;
            exportSchema.AddBuildTargetForCatalog(BuildTarget.StandaloneWindows64);
            exportSchema.AddBuildTargetForCatalog(BuildTarget.StandaloneLinux64);
            exportSchema.AddBuildTargetForCatalog(BuildTarget.StandaloneOSX);
            
            return group;
        }
        public AddressableAssetGroup CreateSceneGroup()
        {
            var group = CreateAddressableGroup("Scenes", BundledAssetGroupSchema.BundlePackingMode.PackSeparately);

            var bundleSchema = group.GetSchema<BundledAssetGroupSchema>();

            return group;
        }
        public AddressableAssetGroup CreatePrefabsGroup()
        {
            var group = CreateAddressableGroup("Prefabs", BundledAssetGroupSchema.BundlePackingMode.PackTogether);

            var bundleSchema = group.GetSchema<BundledAssetGroupSchema>();

            return group;
        }


        public string GetCsProjProperty(string propertyName)
        {
            if (!File.Exists($"{ModPath}/{ModName}.csproj"))
                return string.Empty;

            string cmd = $"dotnet build {ModPath}/{ModName}.csproj -getProperty:{propertyName} -q";

            var property = string.Empty;

            try
            {
                property = DotnetUtils.RunDotnetCommand(cmd);
            }
            catch
            { }

            return property;
        }

        public void Delete()
        {
            var profileSettings = AddressableAssetSettingsDefaultObject.Settings.profileSettings;
        }

    }

    public class SilksongModSettingsList : ScriptableObject
    {
        public string Filter = "";

        public List<SilksongModSettings> Settings;
        public List<SilksongModSettings> FilteredSettings
        {
            get
            {
                return Settings.Where(s => s.ModName.Contains(Filter, StringComparison.OrdinalIgnoreCase)).ToList();
            }
        }
    }

    [CustomEditor(typeof(SilksongModSettings))]
    public class SilksongModSettingsEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            var settings = (SilksongModSettings)target;

            EditorGUI.BeginChangeCheck();

            bool sharedMod = EditorGUILayout.Toggle(new GUIContent("Shared Dependency Mod", "Defines this mod as a dependency for all the other mods in the project. This disables the capability to build mods separately as common Monoscript & Builtins are necessary for the mods to work."), settings.SharedDependencyMod);
        
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(settings, "Change Dependency Setting");
                settings.SharedDependencyMod = sharedMod;
                EditorUtility.SetDirty(settings);
            }        
                
        }
    }

}