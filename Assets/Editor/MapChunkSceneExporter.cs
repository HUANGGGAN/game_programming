using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Exports already separated chunk children, without changing the source prefab or open scenes.</summary>
public class MapChunkSceneExporter : EditorWindow
{
    private GameObject source;
    private string outputFolder = "Assets/Scenes/MapChunks_6x6";
    private static readonly Regex ChunkName = new Regex(@"^map_([0-5])_([0-5])$", RegexOptions.IgnoreCase);
    private static readonly Dictionary<string, RegionType> Terrain = new Dictionary<string, RegionType>(StringComparer.OrdinalIgnoreCase)
    {
        { "water", RegionType.Water }, { "lava", RegionType.Lava },
        { "lavarock", RegionType.Lavarock }, { "lavastone", RegionType.Lavarock },
        { "fire", RegionType.Fire }, { "frozen", RegionType.Frozen }, { "home", RegionType.Home },
        { "icewater", RegionType.IceWater }
    };

    [MenuItem("Tools/Map/Export 6x6 Chunk Scenes")]
    private static void Open()
    {
        var window = GetWindow<MapChunkSceneExporter>("Map Chunk Exporter");
        window.source = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/fmap 1.prefab");
    }
    private void OnGUI()
    {
        source = (GameObject)EditorGUILayout.ObjectField("Source Prefab", source, typeof(GameObject), false);
        outputFolder = EditorGUILayout.TextField("Output Folder", outputFolder);
        EditorGUILayout.HelpBox("Exports map_0_0 through map_5_5 as Map_i_j.unity. Existing files are never overwritten. " +
            "Source prefab, open scenes and Build Settings are preserved.\n\n" +
            "Region types are assigned to named water/lava/lavarock/lavastone/fire/frozen/home/icewater layers with colliders. " +
            "Terrain colliders become triggers; obstacle colliders receive BulletBlocker. Battle-region layers are left as authored.", MessageType.Info);
        using (new EditorGUI.DisabledScope(source == null || EditorApplication.isPlayingOrWillChangePlaymode))
            if (GUILayout.Button("Export 36 Scenes")) Export();
    }
    private void Export()
    {
        Scene originalActive = SceneManager.GetActiveScene();
        Scene exporting = default;
        int saved = 0, regionCount = 0, blockerCount = 0;
        try
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode before exporting scenes.");
            if (!PrefabUtility.IsPartOfPrefabAsset(source)) throw new InvalidOperationException("Select a prefab asset.");
            string folder = outputFolder.Replace('\\', '/').TrimEnd('/');
            if (!folder.StartsWith("Assets/", StringComparison.Ordinal) || folder.Split('/').Any(p => p == ".." || p == "."))
                throw new InvalidOperationException("Output folder must be inside Assets.");
            // Each chunk already contains its own Grids; instantiate only one chunk at a time.
            Transform[] chunks = source.transform.Cast<Transform>().Where(t => ChunkName.IsMatch(t.name)).ToArray();
            if (chunks.Length != 36 || chunks.Select(t => t.name.ToLowerInvariant()).Distinct().Count() != 36)
                throw new InvalidOperationException("Expected 36 unique direct children named map_0_0 through map_5_5.");
            if (source.transform.childCount != 36)
                throw new InvalidOperationException("The prefab has extra root children. Assign them to a chunk before exporting to avoid losing shared content.");
            if (source.GetComponent<Grid>() != null)
                throw new InvalidOperationException("The prefab has a shared root Grid. Move/copy it into each chunk before exporting.");
            if (!UnityEditorInternal.InternalEditorUtility.tags.Contains("BulletBlocker"))
                throw new InvalidOperationException("Create the case-sensitive BulletBlocker tag first.");
            foreach (Transform chunk in chunks)
                if (File.Exists(ScenePath(folder, chunk.name)))
                    throw new InvalidOperationException("Output already exists: " + ScenePath(folder, chunk.name) + ". Choose a fresh folder.");
            Directory.CreateDirectory(folder);
            AssetDatabase.Refresh();
            foreach (Transform chunk in chunks.OrderBy(t => t.name, StringComparer.Ordinal))
            {
                EditorUtility.DisplayProgressBar("Exporting map chunks", chunk.name, saved / 36f);
                exporting = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                GameObject instance = Instantiate(chunk.gameObject, chunk.position, chunk.rotation);
                instance.transform.localScale = chunk.lossyScale;
                instance.name = Path.GetFileNameWithoutExtension(ScenePath(folder, chunk.name));
                SceneManager.MoveGameObjectToScene(instance, exporting);
                if (PrefabUtility.IsPartOfPrefabInstance(instance))
                    PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                ConfigureTerrain(instance, ref regionCount, ref blockerCount);
                GameObject persistent = new GameObject("PersistentObjects", typeof(MapObjectsRoot));
                persistent.transform.SetParent(instance.transform, false);
                if (!EditorSceneManager.SaveScene(exporting, ScenePath(folder, chunk.name)))
                    throw new IOException("Could not save " + chunk.name);
                saved++;
                EditorSceneManager.CloseScene(exporting, true);
                exporting = default;
            }
            AssetDatabase.Refresh();
            Debug.Log($"Exported {saved} chunk scenes to {folder}. Configured {regionCount} regions and {blockerCount} obstacle colliders. Build Settings were not modified.");
            EditorUtility.DisplayDialog("Map export complete", $"Created {saved} scenes in {folder}.\nRegions: {regionCount}\nObstacle colliders: {blockerCount}\n\nInspect the scenes before replacing your old map in Build Settings.", "OK");
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            EditorUtility.DisplayDialog("Map export stopped", error.Message + $"\n\nScenes already exported: {saved}. No existing scenes were overwritten.", "OK");
        }
        finally
        {
            if (exporting.IsValid() && exporting.isLoaded) EditorSceneManager.CloseScene(exporting, true);
            if (originalActive.IsValid() && originalActive.isLoaded) SceneManager.SetActiveScene(originalActive);
            EditorUtility.ClearProgressBar();
        }
    }
    private static string ScenePath(string folder, string name)
    {
        Match match = ChunkName.Match(name);
        return $"{folder}/Map_{match.Groups[1].Value}_{match.Groups[2].Value}.unity";
    }
    private static void ConfigureTerrain(GameObject root, ref int regionCount, ref int blockerCount)
    {
        foreach (Transform layer in root.GetComponentsInChildren<Transform>(true))
        {
            if (!Terrain.TryGetValue(layer.name, out RegionType type) || layer.GetComponentInChildren<Collider2D>(true) == null) continue;
            Region region = layer.GetComponent<Region>();
            if (region == null) region = layer.gameObject.AddComponent<Region>();
            region.SetType(type);
            regionCount++;
        }
        foreach (Collider2D area in root.GetComponentsInChildren<Collider2D>(true))
        {
            bool battleArea = false;
            for (Transform parent = area.transform; parent != null; parent = parent.parent)
                if (parent.name.EndsWith("battleregion", StringComparison.OrdinalIgnoreCase)) { battleArea = true; break; }
            if (battleArea) continue;
            if (area.GetComponentInParent<Region>() != null)
            {
                area.isTrigger = true;
                if (area.CompareTag("BulletBlocker")) area.gameObject.tag = "Untagged";
                if (area is CompositeCollider2D composite) composite.geometryType = CompositeCollider2D.GeometryType.Polygons;
            }
            else if (!area.isTrigger || IsObstacleBranch(area.transform))
            {
                area.gameObject.tag = "BulletBlocker";
                blockerCount++;
            }
        }
    }
    private static bool IsObstacleBranch(Transform target)
    {
        for (Transform parent = target; parent != null; parent = parent.parent)
            if (parent.name.Equals("wall", StringComparison.OrdinalIgnoreCase) || parent.name.EndsWith("_c", StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }
}
