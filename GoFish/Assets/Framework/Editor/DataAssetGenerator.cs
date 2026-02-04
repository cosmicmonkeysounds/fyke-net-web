using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Framework.Data;
using UnityEditor;
using UnityEngine;

namespace Framework.Editor
{
    /// <summary>
    /// Unified editor utility that automatically generates DataAsset ScriptableObjects
    /// for any non-abstract MonoBehaviour that implements an interface tracked by a DataAsset.
    ///
    /// The generator finds all DataAsset&lt;T&gt; types, determines what interface T they track,
    /// then creates assets for MonoBehaviours implementing T that don't have a matching asset.
    /// </summary>
    public static class DataAssetGenerator
    {
        private const string FrameworkFolder = "Assets/Framework";

        /// <summary>
        /// Mapping of interface types to their corresponding DataAsset types.
        /// </summary>
        private static Dictionary<Type, Type> _interfaceToDataAssetMap;

        [MenuItem("Tools/Framework/Generate Missing Data Assets")]
        public static void GenerateMissingDataAssets()
        {
            RefreshDataAssetMap();

            var allMonoBehaviours = FindAllTrackedMonoBehaviours();
            var existingAssets = FindAllExistingDataAssets();

            int created = 0;

            foreach (var (type, scriptPath, interfaceType) in allMonoBehaviours)
            {
                string assetName = type.Name;

                if (existingAssets.Contains(assetName))
                {
                    Debug.Log($"[DataAssetGenerator] Asset already exists for: {assetName}");
                    continue;
                }

                if (!_interfaceToDataAssetMap.TryGetValue(interfaceType, out var dataAssetType))
                {
                    Debug.LogWarning($"[DataAssetGenerator] No DataAsset type found for interface: {interfaceType.Name}");
                    continue;
                }

                string folder = Path.GetDirectoryName(scriptPath)?.Replace("\\", "/");
                if (string.IsNullOrEmpty(folder))
                {
                    folder = FrameworkFolder;
                }

                CreateDataAsset(dataAssetType, assetName, folder);
                created++;
            }

            if (created > 0)
            {
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log($"[DataAssetGenerator] Created {created} new data asset(s).");
            }
            else
            {
                Debug.Log("[DataAssetGenerator] No new data assets needed.");
            }
        }

        [MenuItem("Tools/Framework/List Tracked Interfaces")]
        public static void ListTrackedInterfaces()
        {
            RefreshDataAssetMap();

            Debug.Log($"[DataAssetGenerator] Found {_interfaceToDataAssetMap.Count} tracked interface(s):");
            foreach (var kvp in _interfaceToDataAssetMap)
            {
                Debug.Log($"  - {kvp.Key.Name} -> {kvp.Value.Name}");
            }
        }

        [MenuItem("Tools/Framework/List Tracked MonoBehaviours")]
        public static void ListTrackedMonoBehaviours()
        {
            RefreshDataAssetMap();

            var allMonoBehaviours = FindAllTrackedMonoBehaviours();

            Debug.Log($"[DataAssetGenerator] Found {allMonoBehaviours.Count} tracked MonoBehaviour(s):");
            foreach (var (type, path, interfaceType) in allMonoBehaviours)
            {
                Debug.Log($"  - {type.Name} implements {interfaceType.Name} ({path})");
            }
        }

        /// <summary>
        /// Rebuilds the mapping of interface types to DataAsset types.
        /// </summary>
        private static void RefreshDataAssetMap()
        {
            _interfaceToDataAssetMap = new Dictionary<Type, Type>();

            var dataAssetBaseType = typeof(DataAsset<>);

            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (ShouldSkipAssembly(assembly))
                    continue;

                try
                {
                    foreach (var type in assembly.GetTypes())
                    {
                        // Must be a non-abstract class
                        if (type.IsAbstract || !type.IsClass)
                            continue;

                        // Find if it inherits from DataAsset<T>
                        var baseType = type.BaseType;
                        while (baseType != null)
                        {
                            if (baseType.IsGenericType && baseType.GetGenericTypeDefinition() == dataAssetBaseType)
                            {
                                var interfaceType = baseType.GetGenericArguments()[0];
                                _interfaceToDataAssetMap[interfaceType] = type;
                                break;
                            }
                            baseType = baseType.BaseType;
                        }
                    }
                }
                catch (ReflectionTypeLoadException)
                {
                    // Some assemblies may fail to load types, skip them
                }
            }
        }

        /// <summary>
        /// Finds all non-abstract MonoBehaviours in the Framework folder that implement
        /// any of the tracked interfaces.
        /// </summary>
        private static List<(Type type, string scriptPath, Type interfaceType)> FindAllTrackedMonoBehaviours()
        {
            var monoBehaviourType = typeof(MonoBehaviour);
            var results = new List<(Type, string, Type)>();

            // Get all script assets in the Framework folder
            var scriptGuids = AssetDatabase.FindAssets("t:MonoScript", new[] { FrameworkFolder });
            var scriptPathsByTypeName = new Dictionary<string, string>();

            foreach (var guid in scriptGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var script = AssetDatabase.LoadAssetAtPath<MonoScript>(path);

                if (script != null)
                {
                    var scriptClass = script.GetClass();
                    if (scriptClass != null)
                    {
                        scriptPathsByTypeName[scriptClass.FullName] = path;
                    }
                }
            }

            // Sort interfaces so more derived ones come first
            // This ensures IUIService is matched before IService for UIService
            var sortedInterfaces = _interfaceToDataAssetMap.Keys
                .OrderByDescending(GetInterfaceSpecificity)
                .ToList();

            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (ShouldSkipAssembly(assembly))
                    continue;

                try
                {
                    foreach (var type in assembly.GetTypes())
                    {
                        // Must be a non-abstract class
                        if (type.IsAbstract || !type.IsClass)
                            continue;

                        // Must inherit from MonoBehaviour
                        if (!monoBehaviourType.IsAssignableFrom(type))
                            continue;

                        // Must be in the Framework folder
                        if (!scriptPathsByTypeName.TryGetValue(type.FullName, out string scriptPath))
                            continue;

                        // Check if it implements any tracked interface (most specific first)
                        foreach (var interfaceType in sortedInterfaces)
                        {
                            if (interfaceType.IsAssignableFrom(type))
                            {
                                results.Add((type, scriptPath, interfaceType));
                                break; // Only add once per type, using most specific match
                            }
                        }
                    }
                }
                catch (ReflectionTypeLoadException)
                {
                    // Some assemblies may fail to load types, skip them
                }
            }

            return results;
        }

        /// <summary>
        /// Gets the specificity of an interface based on how many tracked interfaces it extends.
        /// More derived interfaces have higher specificity.
        /// </summary>
        private static int GetInterfaceSpecificity(Type interfaceType)
        {
            int count = 0;
            foreach (var otherInterface in _interfaceToDataAssetMap.Keys)
            {
                if (otherInterface != interfaceType && otherInterface.IsAssignableFrom(interfaceType))
                {
                    count++;
                }
            }
            return count;
        }

        /// <summary>
        /// Finds all existing data assets (anything implementing IDataAsset).
        /// </summary>
        private static HashSet<string> FindAllExistingDataAssets()
        {
            var existingAssets = new HashSet<string>();

            // Find all ScriptableObjects that implement IDataAsset
            foreach (var dataAssetType in _interfaceToDataAssetMap.Values)
            {
                string[] guids = AssetDatabase.FindAssets($"t:{dataAssetType.Name}");

                foreach (string guid in guids)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    string assetName = Path.GetFileNameWithoutExtension(path);
                    existingAssets.Add(assetName);
                }
            }

            return existingAssets;
        }

        /// <summary>
        /// Creates a data asset of the specified type.
        /// </summary>
        private static void CreateDataAsset(Type dataAssetType, string assetName, string folder)
        {
            if (!AssetDatabase.IsValidFolder(folder))
            {
                Debug.LogError($"[DataAssetGenerator] Folder does not exist: {folder}");
                return;
            }

            var dataAsset = ScriptableObject.CreateInstance(dataAssetType);
            string assetPath = $"{folder}/{assetName}.asset";

            AssetDatabase.CreateAsset(dataAsset, assetPath);

            Debug.Log($"[DataAssetGenerator] Created {dataAssetType.Name} asset: {assetPath}");
        }

        private static bool ShouldSkipAssembly(Assembly assembly)
        {
            var name = assembly.FullName;
            return name.StartsWith("Unity") ||
                   name.StartsWith("System") ||
                   name.StartsWith("mscorlib") ||
                   name.StartsWith("netstandard") ||
                   name.StartsWith("Mono") ||
                   name.StartsWith("Microsoft");
        }
    }

    /// <summary>
    /// Asset postprocessor that automatically generates data assets
    /// when scripts are modified within the Framework folder.
    /// </summary>
    public class DataAssetPostprocessor : AssetPostprocessor
    {
        private const string FrameworkFolder = "Assets/Framework";

        private static void OnPostprocessAllAssets(
            string[] importedAssets,
            string[] deletedAssets,
            string[] movedAssets,
            string[] movedFromAssetPaths)
        {
            // Check if any C# scripts in the Framework folder were imported or modified
            bool hasFrameworkScriptChanges = importedAssets.Any(path =>
                path.EndsWith(".cs") && path.StartsWith(FrameworkFolder));

            if (hasFrameworkScriptChanges)
            {
                // Delay execution to ensure assemblies are reloaded
                EditorApplication.delayCall += OnScriptsReloaded;
            }
        }

        private static void OnScriptsReloaded()
        {
            EditorApplication.delayCall -= OnScriptsReloaded;
            DataAssetGenerator.GenerateMissingDataAssets();
        }
    }
}
