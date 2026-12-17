using System;
using System.Linq;
using System.Security.Policy;
using UnityEditor;
# if ADDRESSABLES
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Build;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
#endif
#if ADDRESSABLES_REFERENCER
using AddressableReferencer.Editor.Build;
using AddressableReferencer.Editor.Settings;
#endif
using UnityEngine;

public class AddressablesBuilder
{

#if ADDRESSABLES
    public static AddressableAssetSettings AddressableSettings
    {
        get { return AddressableAssetSettingsDefaultObject.Settings; }
    }
#endif
#if ADDRESSABLES_REFERENCER
    public static AddressableReferencerSettings ReferencerSettings
    {
        get { return AddressableReferencerDefaultObject.Settings; }
    }
#endif

    public static bool Build()
    {

        var refScripts = AssetDatabase.FindAssets("t:BuildScriptReferenceMode");

        if (refScripts.Length == 0)
        {
            return false;
        }

        string BuildScriptPath = AssetDatabase.GUIDToAssetPath(refScripts[0]);
        // string BuildScriptPath = AddressableAssetSettingsDefaultObject.Settings.DataBuilderFolder + "/" + typeof(BuildScriptReferenceMode).Name + ".asset";
        Debug.Log($"Found script path at {BuildScriptPath}");

        var a = AssetDatabase.LoadAssetAtPath<BuildScriptReferenceMode>(BuildScriptPath);
        var builderIndex = AddressableAssetSettingsDefaultObject.Settings.DataBuilders.IndexOf(a);

        Debug.Log($"Found script builder id at {builderIndex}");

        AddressableAssetSettingsDefaultObject.Settings.ActivePlayerDataBuilderIndex = builderIndex;

        AddressableAssetSettings.BuildPlayerContent(out AddressablesPlayerBuildResult result);
        bool success = string.IsNullOrEmpty(result.Error);

        if (!success)
        {
            Console.WriteLine($"Build failed! Error String: {result.Error}");
        }
        else
        {
            Console.WriteLine("Build succeeded!");
        }

        return success;
    }

    public static bool SetIncludeCatalogExportGroups(bool enabled = false)
    {
        var outputGroups = AddressableSettings.groups
            .Where(g => g.HasSchema<ExportCatalogSchema>() && g.HasSchema<BundledAssetGroupSchema>());

        foreach (var group in outputGroups)
            group.GetSchema<BundledAssetGroupSchema>().IncludeInBuild = enabled;

        return outputGroups.All(g => g.GetSchema<BundledAssetGroupSchema>().IncludeInBuild == enabled);
    }

    public static bool EnableSpecificGroup(string buildVar)
    {

        var outputGroups = AddressableSettings.groups
            .Where(g => g.HasSchema<ExportCatalogSchema>() && g.HasSchema<BundledAssetGroupSchema>())
            .Where(g => g.GetSchema<BundledAssetGroupSchema>().BuildPath.GetName(AddressableSettings) == buildVar)
            .Where(g => g.entries.Count > 0);

        if (outputGroups.Count() == 0)
        {
            Debug.LogError($"Mod {buildVar.Replace(".BuildPath", "")} has no group/assets to build!");
            return false;
        }

        SetIncludeCatalogExportGroups(false);

        foreach (var group in outputGroups)
            group.GetSchema<BundledAssetGroupSchema>().IncludeInBuild = true;

        var sharedGroup = outputGroups.First();
        var index = AddressableSettings.groups.IndexOf(sharedGroup);
    
        AddressableSettings.SharedBundleSettingsCustomGroupIndex = index;

        Hash128 hashPrefix = new();
        hashPrefix.Append(buildVar);
        
        AddressableSettings.MonoScriptBundleCustomNaming = hashPrefix.ToString();
        AddressableSettings.BuiltInBundleCustomNaming = hashPrefix.ToString();

        return true;
    }


}
