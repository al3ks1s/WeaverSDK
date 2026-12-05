using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Pipeline.Utilities;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace WeaverSDK.Editor.Settings
{

    public class Test
    {

        [MenuItem("World Weaver/Test")]
        public static void TestF()
        {


            ProgressTracker progressTracker = new();

            string search = "t:Texture2D a:assets";
            List<string> assetsToDelete = new();

            var textures = AssetDatabase.FindAssets(search, new string[] { "Assets/HollowKnightSilksong/Game" });
            
            var filteredTexturesToProcess = new Dictionary<string, string>();
            Dictionary<string, List<string>> textureDependencies = new();

            Debug.Log($"Going through {textures.Length} texture assets");

            foreach (var textureGUID in textures)
            {
                var texturePath = AssetDatabase.GUIDToAssetPath(textureGUID);
                if (SerializedSpriteExists(texturePath))
                {
                    filteredTexturesToProcess[texturePath.Replace(".png", ".asset")] = texturePath;

                    if (AssetImporter.GetAtPath(texturePath) is TextureImporter ti && ti.textureType == TextureImporterType.Default)
                    {
                        ti.textureType = TextureImporterType.Sprite;
                        ti.spriteImportMode = SpriteImportMode.Single;
                        ti.spritePixelsPerUnit = 64;
                        ti.SaveAndReimport();
                        EditorUtility.SetDirty(ti);
                    }
                }
            }
            Debug.Log($"Found {filteredTexturesToProcess.Count} assets that needs to be replaced.");
            AssetDatabase.SaveAssets();

            var allassets = AssetDatabase.GetAllAssetPaths();
            progressTracker.TaskCount = allassets.Length;

            foreach (var path in allassets)
            {
                progressTracker.UpdateTask(path);
                List<string> textureDeps = new();

                if (!path.StartsWith("Assets/") || AssetDatabase.IsValidFolder(path)) continue;

                List<string> paths = new List<string>();

                foreach (var dep in AssetDatabase.GetDependencies(path, false))
                    if (dep != path && filteredTexturesToProcess.TryGetValue(dep, out var depPath))
                        textureDeps.Add(depPath);

                if (textureDeps.Count != 0)
                    textureDependencies[path] = textureDeps; 
            }

            Debug.Log($"Found {textureDependencies.Count} assets that depends on the filtered textures.");

            progressTracker.Dispose();
            progressTracker = new();
            progressTracker.TaskCount = textureDependencies.Count;
            List<string> sceneTasks = new List<string>();

            AssetDatabase.StartAssetEditing();
            try 
            {
                foreach (var textureRefererKVP in textureDependencies)
                {

                    if (textureRefererKVP.Key.EndsWith(".unity"))
                    {
                        sceneTasks.Add(textureRefererKVP.Key);
                        continue;
                    }
                    progressTracker.UpdateTask(textureRefererKVP.Key);
                    ReplaceSerializedReference(textureRefererKVP.Key, textureRefererKVP.Value);
                }
            }
            catch (Exception e)
            {
                Debug.Log(e);
            }
            finally { 
                AssetDatabase.StopAssetEditing();
                AssetDatabase.SaveAssets();
            }

            foreach (var scene in sceneTasks)
            {
                progressTracker.UpdateTask(scene);
                ReplaceSerializedReferenceInScene(scene, textureDependencies[scene]);
            }

            Debug.Log($"Finished");

            progressTracker.Dispose();
        }

        public static bool SerializedSpriteExists(string texturePath)
        {
            return AssetDatabase.AssetPathExists(texturePath) && AssetDatabase.AssetPathExists(texturePath.Replace(".png", ".asset")) && AssetDatabase.GetMainAssetTypeAtPath(texturePath.Replace(".png", ".asset")) == typeof(Sprite);
        }

        public static bool ReplaceSerializedReference(string SourcePath, List<string> dependencies)
        {

            Debug.Log($"Replacing sprites in {SourcePath}");

            List<(Sprite, Sprite)> spriteMaps = dependencies
            .Select(s => (
                newS: AssetDatabase.LoadAssetAtPath<Sprite>(s),
                oldS: AssetDatabase.LoadAssetAtPath<Sprite>(s.Replace(".png", ".asset")))
            )
            .ToList();

            bool changed = false;

            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(SourcePath))
            {
                if (obj == null) continue;
                var so = new SerializedObject(obj);
                var it = so.GetIterator();

                bool modified = false;

                while (it.Next(true))
                {
                    if (it.propertyType == SerializedPropertyType.ObjectReference)
                    {
                        foreach (var (newS, oldS) in spriteMaps)
                        {
                            if (oldS == it.objectReferenceValue)
                            {
                                it.objectReferenceValue = newS;
                                modified = true;
                                break;
                            }
                        }
                    }
                }

                if (modified)
                {
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(obj);
                    changed = true;
                }
            }

            return changed;
        }

        public static bool ReplaceSerializedReferenceInScene(string SourcePath, List<string> dependencies)
        {
            Debug.Log($"Replacing sprites in {SourcePath}");
            List<(Sprite, Sprite)> spriteMaps = dependencies
                .Select(s => (
                    newS: AssetDatabase.LoadAssetAtPath<Sprite>(s), 
                    oldS: AssetDatabase.LoadAssetAtPath<Sprite>(s.Replace(".png", ".asset")))
                )
                .ToList();

            bool changed = false;


            var scene = EditorSceneManager.OpenScene(SourcePath, OpenSceneMode.Single);

            foreach (var rootObject in scene.GetRootGameObjects())
            {
                foreach (var comp in rootObject.GetComponentsInChildren<Component>(true))
                {

                    if (comp == null) continue;
                    var so = new SerializedObject(comp);
                    var it = so.GetIterator();

                    bool modified = false;

                    while (it.Next(true))
                    {
                        if (it.propertyType == SerializedPropertyType.ObjectReference && it.objectReferenceValue != null)
                        {
                            foreach (var (newS, oldS) in spriteMaps)
                            {
                                if (oldS == it.objectReferenceValue)
                                {
                                    it.objectReferenceValue = newS;
                                    modified = true;
                                    break;
                                }
                            }
                        }
                    }

                    if (modified)
                    {
                        so.ApplyModifiedPropertiesWithoutUndo();
                        changed = true;
                    }

                }
            }

            if (changed) EditorSceneManager.SaveScene(scene);

            return changed;
        }
    }
}