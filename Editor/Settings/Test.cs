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

        [MenuItem("WorldWeaver/Test")]
        public static void TestF()
        {
            ProgressTracker progressTracker = new();

            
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