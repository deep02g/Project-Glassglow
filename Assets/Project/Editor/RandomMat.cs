using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

public class RandomMat : EditorWindow
{
    public List<Material> materials = new List<Material>();
    public List<GameObject> targetObjects = new List<GameObject>();

    [MenuItem("Tools/Random Material Distributor")]
    public static void ShowWindow()
    {
        GetWindow<RandomMat>("Material Distributor");
    }

    void OnGUI()
    {
        GUILayout.Label("Random Material Distribution", EditorStyles.boldLabel);

        // Materials section
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Materials:", EditorStyles.boldLabel);

        for (int i = 0; i < materials.Count; i++)
        {
            materials[i] = (Material)EditorGUILayout.ObjectField($"Material {i + 1}", materials[i], typeof(Material), false);
        }

        if (GUILayout.Button("Add Material Slot"))
        {
            materials.Add(null);
        }

        if (GUILayout.Button("Remove Last Material"))
        {
            if (materials.Count > 0)
                materials.RemoveAt(materials.Count - 1);
        }

        // Target objects section
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Target Objects:", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("Select objects in the scene, then click 'Get Selected Objects'", MessageType.Info);

        if (GUILayout.Button("Get Selected Objects"))
        {
            targetObjects.Clear();
            foreach (GameObject obj in Selection.gameObjects)
            {
                if (obj.GetComponent<Renderer>() != null)
                {
                    targetObjects.Add(obj);
                }
            }
        }

        EditorGUILayout.LabelField($"Objects found with renderers: {targetObjects.Count}");

        // Apply materials
        EditorGUILayout.Space();
        if (GUILayout.Button("Apply Random Materials"))
        {
            ApplyRandomMaterials();
        }
    }

    void ApplyRandomMaterials()
    {
        if (materials.Count == 0 || targetObjects.Count == 0)
        {
            EditorUtility.DisplayDialog("Error", "Please assign materials and select target objects first.", "OK");
            return;
        }

        // Remove null materials
        materials.RemoveAll(m => m == null);

        if (materials.Count == 0)
        {
            EditorUtility.DisplayDialog("Error", "No valid materials found.", "OK");
            return;
        }

        Undo.RecordObjects(targetObjects.ToArray(), "Apply Random Materials");

        foreach (GameObject obj in targetObjects)
        {
            Renderer renderer = obj.GetComponent<Renderer>();
            if (renderer != null)
            {
                Material randomMaterial = materials[Random.Range(0, materials.Count)];
                renderer.material = randomMaterial;
            }
        }

        Debug.Log($"Applied random materials to {targetObjects.Count} objects using {materials.Count} materials.");
    }
}
