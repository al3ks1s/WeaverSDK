using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace WeaverSDK.Playmode
{
    public static class LibraryFixer
    {

        public static List<tk2dSpriteAnimation> HeldAnimations = new List<tk2dSpriteAnimation>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void OnPlayModeStateChanged()
        {
            LoadAndHoldLibraries();

            //RebuildLibraryLookups();
            Debug.Log($"[SilkroadAnimationFixer] Finished revalidating lookups");
        }

        private static void LoadAndHoldLibraries()
        {
            var assets = AssetDatabase.GetAllAssetPaths();
            
            foreach (var asset in assets)
            {
                if (AssetDatabase.GetMainAssetTypeAtPath(asset) == typeof(GameObject))
                {
                    GameObject go = AssetDatabase.LoadMainAssetAtPath(asset) as GameObject;
                    if (go.GetComponentInChildren<tk2dSpriteAnimation>())
                    {
                        RebuildLookup(go.GetComponentInChildren<tk2dSpriteAnimation>());
                    }
                }
            }
        }

        private static void RebuildLibraryLookups()
        {
            foreach (var anim in HeldAnimations)
            {
                RebuildLookup(anim);
            }
        }

        private static void RebuildLookup(tk2dSpriteAnimation anim)
        {
            try
            {
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                var lookupField = typeof(tk2dSpriteAnimation).GetField("lookup", flags);
                if (lookupField?.GetValue(anim) is IDictionary dict)
                    dict.Clear();

                var validField = typeof(tk2dSpriteAnimation).GetField("isValid", flags);
                validField?.SetValue(anim, false);

                anim.ValidateLookup();
            }
            catch
            {
                // ignore; lookup will be rebuilt lazily on first GetClipByName
            }
        }
    }
}
