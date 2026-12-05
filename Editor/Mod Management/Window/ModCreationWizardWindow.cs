using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using WeaverSDK.Editor.Settings;

namespace WeaverSDK.Editor.ModManagement { 

    public class ModCreationWizardWindow : EditorWindow
    {
        private enum HookStyle
        {
            harmony,
            monodetour
        }

        // [MenuItem("WorldWeaver/Mod Manager/Create Mod")]
        public static ModCreationWizardWindow Open()
        {
            var window = GetWindow<ModCreationWizardWindow>("Mod Creation Wizard");

            window.minSize = new Vector2(750, 300);
            
            return window;
        }

        private string ModName = "SilksongMod1";

        private string OutputPath = string.Empty;

        private string gitUsername = string.Empty;

        private string thunderstoreUsername = string.Empty;

        private string silksongInstallPath = "C:/Program Files (x86)/Steam/steamapps/common/Hollow Knight Silksong";

        private string GameVersion = "latest";

        private bool enablePolysharp = false;

        private bool createDefaultAddressableGroups = true;

        private bool sharedDependency = false;

        private HookStyle hookStyle = HookStyle.harmony;

        public string DotnetCommand
        {
            get
            {
                return $"dotnet new silksongpluginunityeditor " +
                    $"--name \"{ModName}\" " +
                    $"-o \"{OutputPath}/{ModName}\" " +
                    $"--username \"{gitUsername}\" " +
                    (thunderstoreUsername.Equals(string.Empty) ? $" " : $"--thunderstore-username \"{thunderstoreUsername}\" ") +
                    $"--silksong-install-path \"{silksongInstallPath}\" " +
                    $"--unity-project-path \"{Path.GetDirectoryName(Application.dataPath)}\" " +
                    $"--unity-project-mod-path \"{WeaverSDKSettings.Instance.ModFolderAssetPath}\" " +
                    $"--game-version {GameVersion} " +
                    (enablePolysharp ? "--polysharp" : " ") +
                    $"--hook-style {Enum.GetName(typeof(HookStyle), hookStyle)}";
            }
        }

        public void OnEnable()
        {
            
        }

        public void OnGUI()
        {
            Rect contentRect = new Rect(0, 0, position.width, position.height);

            var oldWidth = EditorGUIUtility.labelWidth;
            EditorGUIUtility.labelWidth = EditorStyles.label.CalcSize(new GUIContent("Create Default Addressable Groups")).x + 10f;

            GUILayout.BeginArea(contentRect);
            GUILayout.BeginVertical();
            
            GUILayout.Space(5);
            GUILayout.Label(new GUIContent("Mod Project Template"));
            GUILayout.Space(5);
            ModName = EditorGUILayout.TextField(new GUIContent("Mod Name", "The Name of the mod that will be used for the template"), ModName, EditorStyles.textField);

            GUILayout.BeginHorizontal();
            OutputPath = EditorGUILayout.TextField(new GUIContent("Mod Path", "The path where the project will be installed."), OutputPath, EditorStyles.textField);
            if (GUILayout.Button(new GUIContent("..."), GUILayout.Width(30))) { 
                var selectedPath = EditorUtility.OpenFolderPanel("Mod Creation Wizard", Path.GetDirectoryName(Application.dataPath), "");
                if (!selectedPath.Equals(string.Empty)) { 
                    if (Path.GetFullPath(selectedPath).StartsWith(Path.GetDirectoryName(Application.dataPath)))
                    {
                        EditorUtility.DisplayDialog("Mod Creation Wizard", "Please select a path outside of the Unity Project folder.", "Ok");
                    }
                    else 
                    {
                        OutputPath = selectedPath;
                    }
                }
            }
            GUILayout.EndHorizontal();

            gitUsername = EditorGUILayout.TextField(new GUIContent("Github Username", "Your Github Username"), gitUsername, EditorStyles.textField);
            thunderstoreUsername = EditorGUILayout.TextField(new GUIContent("Thunderstore Username", "Your Thunderstore username. Can be left blank, will use github username as fallback."), thunderstoreUsername, EditorStyles.textField);

            GUILayout.BeginHorizontal(); 
            silksongInstallPath = EditorGUILayout.TextField(new GUIContent("Hollow Knight: Silksong Path", "The Path toward your game installation."), silksongInstallPath, EditorStyles.textField);
            if (GUILayout.Button(new GUIContent("..."), GUILayout.Width(30)))
            {
                var selectedPath = EditorUtility.OpenFolderPanel("Mod Creation Wizard", Path.GetDirectoryName(Application.dataPath), "");
                if (!selectedPath.Equals(string.Empty))
                {
                    silksongInstallPath = selectedPath;
                }
            }
            GUILayout.EndHorizontal();

            GameVersion = EditorGUILayout.TextField(new GUIContent("Game Version", "The game version for which the mod will be built. Prefer latest."), GameVersion, EditorStyles.textField);
            enablePolysharp = EditorGUILayout.Toggle(new GUIContent("Enable Polysharp", ""), enablePolysharp, EditorStyles.toggle);
            hookStyle = (HookStyle)EditorGUILayout.EnumPopup(new GUIContent("Hook Style:"), hookStyle);

            GUILayout.Space(20);

            GUILayout.Label(new GUIContent("Editor & Addressables Settings"));
            GUILayout.Space(5); createDefaultAddressableGroups = EditorGUILayout.Toggle(new GUIContent("Create Default Addressable Groups", "Create Several Addressable groups for the mod."), createDefaultAddressableGroups, EditorStyles.toggle);
            GUILayout.Space(20);

            if (GUILayout.Button(new GUIContent("Create Mod")))
            {
                CreateMod();    
            }

            GUILayout.EndVertical();
            GUILayout.EndArea();


            EditorGUIUtility.labelWidth = oldWidth;
            
        }

        public void CreateMod()
        {
            if (OutputPath.Equals(string.Empty)) { 
                EditorUtility.DisplayDialog("Mod Creation Wizard", "Please select the path at which the mod will be created.", "Ok");
                return;
            }
            if (gitUsername.Equals(string.Empty))
            {
                EditorUtility.DisplayDialog("Mod Creation Wizard", "Please fill in your git username.", "Ok");
                return;
            }

            if (thunderstoreUsername.Equals(string.Empty))
                thunderstoreUsername = gitUsername;

            if (File.Exists($"{OutputPath}/{ModName}/{ModName + ".csproj"}"))
            {
                EditorUtility.DisplayDialog("Mod Creation Wizard", "A Mod with the same name already exists in that folder.", "Ok");
                return;
            }

            try
            {
                DotnetUtils.RunDotnetCommand(DotnetCommand);
            }
            catch (Exception e)
            {
                EditorUtility.DisplayDialog("Mod Creation Wizard", "An error occured during the creation of the mod. Check the console for more details.", "Ok");
                Debug.LogException(e);
            }
            
            var newModSettings = SilksongModSettings.Create(ModName, $"{OutputPath}/{ModName}", thunderstoreUsername, sharedDependency);
            if (newModSettings == null)
            {
                Debug.LogError($"The Mod project was created but a corresponding asset couldn't be created.");
            }

            if (createDefaultAddressableGroups) { 
                newModSettings.CreateSceneGroup();
                newModSettings.CreatePrefabsGroup();
            }

            ModManager.UpdateItems();
            ModManager.RefreshItems();

            newModSettings.OpenIDE();
            Close();
        }
    }

}