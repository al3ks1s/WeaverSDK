using AddressableReferencer.Editor.Settings;
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEditor.IMGUI.Controls;

using UnityEngine;
using UnityEngine.UIElements;
using WeaverSDK.Editor.Settings;

namespace WeaverSDK.Editor.ModManagement
{
    public class ModManager : EditorWindow
    {

        SearchField m_SearchField; 
        string searchString = "";

        const int k_SearchHeight = 20; 

        public AddressableAssetSettings AddressableSettings
        {
            get { return AddressableAssetSettingsDefaultObject.Settings; }
        }
        public AddressableReferencerSettings ReferencerSettings
        {
            get { return AddressableReferencerDefaultObject.Settings; }
        }

        private MultiColumnListView m_ListView;
        private SilksongModSettingsList settingsList;

        [MenuItem("WorldWeaver/Mod Manager", priority = 0)]
        public static void Open()
        {
            var window = GetWindow<ModManager>("Mod Manager");
            window.minSize = new Vector2(430, 250);
        }

        public static void RefreshItems()
        {
            if (!EditorWindow.HasOpenInstances<ModManager>())
                return;

            var window = GetWindow<ModManager>("Mod Manager");
            window.m_ListView.RefreshItems();
        }
        public static void UpdateItems()
        {
            if (!EditorWindow.HasOpenInstances<ModManager>())
                return;

            var window = GetWindow<ModManager>("Mod Manager");
            window.UpdateList();
        }

        public void OnEnable()
        {
            settingsList = new SilksongModSettingsList
            {
                Settings = new List<SilksongModSettings>()
            };

            var modsGuids = AssetDatabase.FindAssets($"t:{typeof(SilksongModSettings)}");
            foreach (var mod in modsGuids)
            {
                var assetPath = AssetDatabase.GUIDToAssetPath(mod);
                settingsList.Settings.Add(AssetDatabase.LoadAssetAtPath<SilksongModSettings>(assetPath));
            }
            
            Label MakeLabelCell()
            {
                var label = new Label();
                label.style.unityTextAlign = TextAnchor.MiddleLeft;
                label.style.flexGrow = 1;          // fill the cell height so MiddleLeft has room to center
                label.style.paddingLeft = 4;
                return label;
            }

            m_SearchField = new SearchField();
            m_ListView = new MultiColumnListView
            {
                itemsSource = settingsList.FilteredSettings,
                selectionType = SelectionType.Single,
                showBorder = true,
                showAlternatingRowBackgrounds = AlternatingRowBackground.ContentOnly
            };
            m_ListView.columns.stretchMode = Columns.StretchMode.GrowAndFill;
            m_ListView.columns.Add(new Column { title = "Mod Name", width = 300, stretchable = false, makeCell = () => MakeLabelCell(), bindCell = (e, i) => ((Label)e).text = " " + settingsList.Settings[i].ModName + (settingsList.Settings[i].SharedDependencyMod ? " (Shared Dependency)" : "") });
            m_ListView.columns.Add(new Column { title = "Version", width = 100, stretchable = false, makeCell = () => MakeLabelCell(), bindCell = (e, i) => ((Label)e).text = settingsList.Settings[i].Version });
            m_ListView.columns.Add(new Column { title = "Mod Path", stretchable = true, makeCell = () => MakeLabelCell(), bindCell = (e, i) => ((Label)e).text = settingsList.Settings[i].ModPath });
            m_ListView.columns.Add(new Column { title = "Build Configuration", width = 130, stretchable = false, makeCell = () => new EnumField(SilksongModSettings.BuildConfiguration.Debug) { style = { unityTextAlign = TextAnchor.MiddleLeft, marginBottom = 0, marginTop = 0, flexGrow = 1 } }, bindCell = (e, i) => ((EnumField)e).value = settingsList.Settings[i].configuration });
            m_ListView.columns.Add(new Column {
                title = "Operations",
                width = 415,
                stretchable = false,
                makeCell = () =>
                {
                    var row = new VisualElement { style = { flexDirection = FlexDirection.Row, alignItems = Align.Center, flexGrow = 1 } };
                    row.Add(new Button { name = "createAd9sGroup", text = "Create Addressable Group", style = { marginTop = 0, marginBottom = 0 } });
                    row.Add(new Button { name = "open", text = "Open IDE", style = { marginTop = 0, marginBottom = 0 } });
                    row.Add(new Button { name = "buildDll", text = "Build DLL", style = { marginTop = 0, marginBottom = 0 } });
                    row.Add(new Button { name = "buildAsset", text = "Build Assets", style = { marginTop = 0, marginBottom = 0 } });
                    return row;
                },
                bindCell = (e, i) =>
                {
                    var mod = settingsList.Settings[i];

                    var createAd9sGroup = e.Q<Button>("createAd9sGroup");
                    var open = e.Q<Button>("open");
                    var buildDll = e.Q<Button>("buildDll");
                    var buildAsset = e.Q<Button>("buildAsset");
                    buildAsset.SetEnabled(WeaverSDKSettings.Instance.BuildAllModAssetsSeparately);

                    createAd9sGroup.clickable = new Clickable(() => {
                        var menu = new GenericMenu();

                        menu.AddItem(new GUIContent("Create Scene Group"), false, () => { var group = mod.CreateSceneGroup(); if (group != null) Selection.activeObject = group; });
                        menu.AddItem(new GUIContent("Create Prefabs Group"), false, () => { var group = mod.CreatePrefabsGroup(); if (group != null) Selection.activeObject = group; });
                        menu.AddSeparator("");
                        menu.AddItem(new GUIContent("Create Custom Group"), false, () => {

                            var displayRect = createAd9sGroup.worldBound;

                            try
                            {
                                displayRect.y += 22f;
                                UnityEditor.PopupWindow.Show(displayRect,
                                    new CustomAddressableGroupPopup(position.width, position.height, 0, AddressableSettings, mod));
                            }
                            catch (ExitGUIException)
                            {
                                // Exception not being caught through OnGUI call
                            }

                        });

                        menu.DropDown(createAd9sGroup.worldBound);
                    });
                    open.clickable = new Clickable(() => { OpenIDE(mod); });
                    buildDll.clickable = new Clickable(() => { BuildDLL(mod); });
                    buildAsset.clickable = new Clickable(() => { BuildAssets(mod); });
                }
            });

            m_ListView.selectedIndicesChanged += (ids) => {

                var selected = m_ListView.selectedIndex;
                if (selected == -1) return;

                var setting = settingsList.Settings[selected];
                if (setting == null) return;

                EditorGUIUtility.PingObject(setting);
                Selection.activeObject = setting;

            };

            m_ListView.style.marginRight = 0;

        }
        public void CreateGUI()
        {
            var root = rootVisualElement;
            root.style.flexDirection = FlexDirection.Column;

            var toolbar = new IMGUIContainer(RenderToolBar);
            toolbar.style.height = k_SearchHeight;
            toolbar.style.flexShrink = 0;
            root.Add(toolbar);

            m_ListView.style.flexGrow = 1;
            root.Add(m_ListView);
        }
        public void OnGUI()
        {
            PopulateStyles();

        }

        // Gui Methods
        // ------------------------------------

        public void RenderToolBar()
        {
            GUILayout.BeginHorizontal(EditorStyles.toolbar);

            {
                CreateMod();
                ImportMod();
                CreateProfileDropdown();

                GUILayout.FlexibleSpace();

                BuildAllDLL();
                BuildAllAssets();
                SearchBar();
            }

            GUILayout.EndHorizontal();
        }
        public void CreateMod()
        {
            var modCreateContent = new GUIContent("Create Mod", "Create a new mod using the Editor Templates");
            var modCreateContentRect = GUILayoutUtility.GetRect(modCreateContent, EditorStyles.toolbarDropDown);

            if (EditorGUI.DropdownButton(modCreateContentRect, modCreateContent, FocusType.Passive, EditorStyles.toolbarDropDown))
            {
                var menu = new GenericMenu();
                menu.AddItem(new GUIContent("Create New Mod"), false, CreateNewMod);
                menu.AddSeparator(string.Empty);

                menu.DropDown(modCreateContentRect);
            }
        }
        public void ImportMod()
        {
            var modImportContent = new GUIContent("Import Mod", "Import existing mod from and external folder.");
            var modImportContentRect = GUILayoutUtility.GetRect(modImportContent, EditorStyles.toolbarDropDown);

            if (EditorGUI.DropdownButton(modImportContentRect, modImportContent, FocusType.Passive, EditorStyles.toolbarDropDown))
            {
                var menu = new GenericMenu();
                menu.AddItem(new GUIContent("Import External Mod"), false, ImportExternalMod);
                menu.AddSeparator(string.Empty);

                menu.DropDown(modImportContentRect);
            }
        }
        public void CreateProfileDropdown()
        {
            var activeProfileName = AddressableSettings.profileSettings.GetProfileName(AddressableSettings.activeProfileId);
            if (string.IsNullOrEmpty(activeProfileName))
            {
                AddressableSettings.activeProfileId = null; //this will reset it to default.
                activeProfileName = AddressableSettings.profileSettings.GetProfileName(AddressableSettings.activeProfileId);
            }

            var profileButton = new GUIContent("Profile: " + activeProfileName, "The active collection of build path settings");

            Rect r = GUILayoutUtility.GetRect(profileButton, m_ButtonStyle, GUILayout.Width(150f));
            if (EditorGUI.DropdownButton(r, profileButton, FocusType.Passive, EditorStyles.toolbarDropDown))
            {
                //GUIUtility.hotControl = 0;
                var menu = new GenericMenu();

                var nameList = AddressableSettings.profileSettings.GetAllProfileNames();

                foreach (var name in nameList)
                {
                    menu.AddItem(new GUIContent(name), name == activeProfileName, SetActiveProfile, name);
                }

                menu.AddSeparator(string.Empty);
                menu.DropDown(r);
            }
        }
        public void BuildAllDLL()
        {
            var modBuildDLLContent = new GUIContent("Build DLLs", "Build Mod Dlls & import them into the project.");
            var modBuildDLLContentRect = GUILayoutUtility.GetRect(modBuildDLLContent, EditorStyles.toolbarDropDown);

            if (EditorGUI.DropdownButton(modBuildDLLContentRect, modBuildDLLContent, FocusType.Passive, EditorStyles.toolbarDropDown))
            {
                var menu = new GenericMenu();
                menu.AddItem(new GUIContent("Build All Dlls"), false, BuildDLL);
                menu.AddSeparator(string.Empty);

                menu.DropDown(modBuildDLLContentRect);
            }
        }
        public void BuildAllAssets()
        {
            var modBuildAssetsContent = new GUIContent("Build Assets", "Build Mod Assets & Export Catalogs to the Mod's assets folders.");
            var modBuildAssetsContentRect = GUILayoutUtility.GetRect(modBuildAssetsContent, EditorStyles.toolbarDropDown);

            if (EditorGUI.DropdownButton(modBuildAssetsContentRect, modBuildAssetsContent, FocusType.Passive, EditorStyles.toolbarDropDown))
            {
                var menu = new GenericMenu();
                menu.AddItem(
                    new GUIContent("Build Mods Assets Separately", "Asset building strategy. Building separately will create mods completely independent from each other but will take more time. See the guide for more information."),
                    WeaverSDKSettings.Instance.BuildAllModAssetsSeparately,
                    () => { }
                );

                menu.AddSeparator(string.Empty);
                menu.AddItem(new GUIContent("Build All Assets and Catalogs"), false, BuildAssets);

                menu.DropDown(modBuildAssetsContentRect);
            }
        }
        public void SearchBar()
        {

            Rect searchRect = GUILayoutUtility.GetRect(0, position.width * 0.6f, 16f, 16f, m_SearchStyles[0], GUILayout.MinWidth(65), GUILayout.MaxWidth(300));
            Rect popupPosition = searchRect;
            popupPosition.width = 20;

            var newSearchString = m_SearchField.OnGUI(searchRect, searchString, m_SearchStyles[0], m_SearchStyles[1], m_SearchStyles[2]);
            
            if (!string.Equals(newSearchString, searchString))
            {
                searchString = newSearchString;
                settingsList.Filter = searchString;
                m_ListView.itemsSource = settingsList.FilteredSettings;
                m_ListView.RefreshItems();
            }

        }
        public void UpdateList()
        {
            settingsList.Settings.Clear();

            var modsGuids = AssetDatabase.FindAssets($"t:{typeof(SilksongModSettings)} {searchString}");
            foreach (var mod in modsGuids)
            {
                var assetPath = AssetDatabase.GUIDToAssetPath(mod);
                settingsList.Settings.Add(AssetDatabase.LoadAssetAtPath<SilksongModSettings>(assetPath));
            }

            m_ListView.RefreshItems();
        }

        // Processing
        // ------------------------------------
        public void CreateNewMod()
        {
            ModCreationWizardWindow.Open();
        }
        public void ImportExternalMod()
        {
            var csprojPath = EditorUtility.OpenFilePanel("Select your mod's csProj file.", Path.GetDirectoryName(Application.dataPath), "csproj");

            if (string.IsNullOrEmpty(csprojPath))
            {
                EditorUtility.DisplayDialog("File Error", "Please enter a valid project file.", "Ok");
                return;
            }

            EditorUtility.DisplayDialog("Import External Mod", "The mod won't be automatically built into the editor project as it was externally imported. Please make the necessary changes to the csproj. See the doc.", "Ok");

            if (SilksongModSettings.Import(csprojPath) != null)
                UpdateList();
            
        }
        public void OpenIDE(SilksongModSettings mod)
        {
            mod.OpenIDE();
        }
        public void BuildDLL()
        {
            foreach (var mod in settingsList.FilteredSettings)
            {
                BuildDLL(mod);
            }
        }
        public void BuildDLL(SilksongModSettings mod)
        {
            mod.BuildDLL();
        }
        public void BuildAssets()
        {
            if (WeaverSDKSettings.Instance.BuildAllModAssetsSeparately) { 
                foreach (var mod in settingsList.FilteredSettings)
                {
                    BuildAssets(mod);
                }
            } 
            else
            {
                AddressablesBuilder.SetIncludeCatalogExportGroups(true);
                AddressablesBuilder.Build();
            }
        }
        public void BuildAssets(SilksongModSettings mod)
        {
            mod.BuildAssets();
        }
        void SetActiveProfile(object context)
        {
            var n = context as string;
            AddressableAssetSettingsDefaultObject.Settings.activeProfileId = AddressableAssetSettingsDefaultObject.Settings.profileSettings.GetProfileId(n);
        }


        // Stylish corner
        // ------------------------------------
        [NonSerialized]
        List<GUIStyle> m_SearchStyles;
        [NonSerialized]
        GUIStyle m_ButtonStyle;
        [NonSerialized]
        Texture2D m_MenuIcon;
        public void PopulateStyles()
        {
            if (m_SearchStyles == null)
            {
                m_SearchStyles = new List<GUIStyle>();

                string toolbarSearchTextField = "ToolbarSeachTextFieldPopup";
                string toolbarSearchCancelButton = "ToolbarSeachCancelButton";
                string toolbarSearchCancelButtonEmpty = "ToolbarSeachCancelButtonEmpty";

                if (!HasStyle(toolbarSearchTextField))
                {
                    toolbarSearchTextField = "ToolbarSearchTextFieldPopup";
                    toolbarSearchCancelButton = "ToolbarSearchCancelButton";
                    toolbarSearchCancelButtonEmpty = "ToolbarSearchCancelButtonEmpty";
                }

                m_SearchStyles.Add(GetStyle(toolbarSearchTextField)); //GetStyle("ToolbarSearchTextField");
                m_SearchStyles.Add(GetStyle(toolbarSearchCancelButton));
                m_SearchStyles.Add(GetStyle(toolbarSearchCancelButtonEmpty));

            }

            if (m_ButtonStyle == null)
                m_ButtonStyle = GetStyle("ToolbarButton");
            if (m_MenuIcon == null)
                m_MenuIcon = EditorGUIUtility.FindTexture("_Menu");
        }
        GUIStyle GetStyle(string styleName)
        {
            GUIStyle s = UnityEngine.GUI.skin.FindStyle(styleName);
            if (s == null)
                s = EditorGUIUtility.GetBuiltinSkin(EditorSkin.Inspector).FindStyle(styleName);
            if (s == null)
            {
                Debug.LogError("Missing built-in guistyle " + styleName);
                s = new GUIStyle();
            }

            return s;
        }
        internal static bool HasStyle(string styleName)
        {
            GUIStyle s = UnityEngine.GUI.skin.FindStyle(styleName);
            if (s == null)
                s = EditorGUIUtility.GetBuiltinSkin(EditorSkin.Inspector).FindStyle(styleName);
            if (s == null)
                return false;

            return true;
        }

    }

    class CustomAddressableGroupPopup : PopupWindowContent
    {
        internal float m_WindowWidth;
        internal float m_WindowHeight;
        internal float m_xOffset;
        internal bool m_NeedsFocus = true;
        internal AddressableAssetSettings m_Settings;
        internal SilksongModSettings m_modSettings;

        internal string GroupName = "";
        internal BundledAssetGroupSchema.BundlePackingMode BundlePackingMode = BundledAssetGroupSchema.BundlePackingMode.PackTogether;

        public CustomAddressableGroupPopup(float width, float height, float xOffset, AddressableAssetSettings settings, SilksongModSettings modSettings)
        {
            m_WindowWidth = width;
            m_WindowHeight = height;
            m_xOffset = xOffset;
            m_Settings = settings;
            m_modSettings = modSettings;
        }

        public override Vector2 GetWindowSize()
        {
            float width = Mathf.Clamp(m_WindowWidth * 0.375f, Mathf.Min(300, m_WindowWidth - m_xOffset), m_WindowWidth);
            float height = Mathf.Clamp(65, Mathf.Min(65, m_WindowHeight), m_WindowHeight);
            return new Vector2(width, height);
        }

        public override void OnGUI(Rect windowRect)
        {
            GUILayout.Space(5);
            Event evt = Event.current;
            bool hitEnter = evt.type == EventType.KeyDown && (evt.keyCode == KeyCode.Return || evt.keyCode == KeyCode.KeypadEnter);
            EditorGUIUtility.labelWidth = 90;

            GroupName = EditorGUILayout.TextField("Group Name", GroupName);
            BundlePackingMode = (BundledAssetGroupSchema.BundlePackingMode)EditorGUILayout.EnumPopup(new GUIContent("Packing Mode"), BundlePackingMode);

            if (GUILayout.Button("Create") || hitEnter)
            {
                if (string.IsNullOrEmpty(GroupName))
                {
                    Debug.LogError($"The group name cannot be empty.");
                    return;
                } 
                else
                {
                    m_modSettings.CreateAddressableGroup(GroupName, BundlePackingMode);
                    editorWindow.Close();
                }
            }
        }

    }
}