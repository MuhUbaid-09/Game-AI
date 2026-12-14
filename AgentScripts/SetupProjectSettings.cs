using System;
using UnityEditor;
using UnityEngine;

public static class SetupProjectSettings
{
    public static string Run()
    {
        ConfigureTagManager();
        ConfigurePhysics2D();
        ConfigureBuildSettings();
        AssetDatabase.SaveAssets();
        return "ProjectSettings configured successfully.";
    }

    private static void ConfigureTagManager()
    {
        var tagManagerAsset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
        if (tagManagerAsset == null || tagManagerAsset.Length == 0)
            throw new InvalidOperationException("TagManager.asset not found.");

        var so = new SerializedObject(tagManagerAsset[0]);
        var layersProp = so.FindProperty("layers");

        SetLayer(layersProp, 6, "Player");
        SetLayer(layersProp, 7, "PlayerCar");
        SetLayer(layersProp, 8, "NPCCar");
        SetLayer(layersProp, 9, "WallPillar");
        SetLayer(layersProp, 10, "PedestrianBridge");
        SetLayer(layersProp, 11, "TriggerZone");
        SetLayer(layersProp, 12, "Guest");

        var sortingLayersProp = so.FindProperty("m_SortingLayers");
        string[] desiredSorting = { "Default", "Ground", "Markings", "Entities", "Vehicles", "Canopy", "WorldUI" };
        for (int i = 0; i < desiredSorting.Length; i++)
        {
            EnsureSortingLayer(sortingLayersProp, desiredSorting[i]);
        }

        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetLayer(SerializedProperty layersProp, int index, string name)
    {
        if (index < layersProp.arraySize)
        {
            layersProp.GetArrayElementAtIndex(index).stringValue = name;
        }
    }

    private static void EnsureSortingLayer(SerializedProperty sortingLayersProp, string layerName)
    {
        for (int i = 0; i < sortingLayersProp.arraySize; i++)
        {
            var entry = sortingLayersProp.GetArrayElementAtIndex(i);
            if (entry.FindPropertyRelative("name").stringValue == layerName)
                return;
        }

        int newIndex = sortingLayersProp.arraySize;
        sortingLayersProp.InsertArrayElementAtIndex(newIndex);
        var newEntry = sortingLayersProp.GetArrayElementAtIndex(newIndex);
        newEntry.FindPropertyRelative("name").stringValue = layerName;
        newEntry.FindPropertyRelative("uniqueID").intValue = layerName.GetHashCode();
        newEntry.FindPropertyRelative("locked").boolValue = false;
    }

    private static void ConfigurePhysics2D()
    {
        Physics2D.gravity = Vector2.zero;

        const int player = 6;
        const int playerCar = 7;
        const int npcCar = 8;
        const int wallPillar = 9;
        const int bridge = 10;
        const int triggerZone = 11;
        const int guest = 12;

        // Player
        Physics2D.IgnoreLayerCollision(player, playerCar, false); // Solid body collision; InteractionTrigger uses TriggerZone (layer 11)
        Physics2D.IgnoreLayerCollision(player, npcCar, false);
        Physics2D.IgnoreLayerCollision(player, wallPillar, false);
        Physics2D.IgnoreLayerCollision(player, bridge, true);
        Physics2D.IgnoreLayerCollision(player, triggerZone, false);
        Physics2D.IgnoreLayerCollision(player, guest, false);

        // Guest (blocks Player, PlayerCar, and NPCCar so nobody can walk/drive through waiting guests)
        Physics2D.IgnoreLayerCollision(guest, playerCar, false);
        Physics2D.IgnoreLayerCollision(guest, npcCar, false);
        Physics2D.IgnoreLayerCollision(guest, wallPillar, true);
        Physics2D.IgnoreLayerCollision(guest, bridge, true);
        Physics2D.IgnoreLayerCollision(guest, triggerZone, true);
        Physics2D.IgnoreLayerCollision(guest, guest, true);

        // PlayerCar
        Physics2D.IgnoreLayerCollision(playerCar, playerCar, false);
        Physics2D.IgnoreLayerCollision(playerCar, npcCar, false);
        Physics2D.IgnoreLayerCollision(playerCar, wallPillar, false);
        Physics2D.IgnoreLayerCollision(playerCar, bridge, false); // Blocked by PedestrianBridge
        Physics2D.IgnoreLayerCollision(playerCar, triggerZone, false);

        // NPCCar
        Physics2D.IgnoreLayerCollision(npcCar, npcCar, false);
        Physics2D.IgnoreLayerCollision(npcCar, wallPillar, false);
        Physics2D.IgnoreLayerCollision(npcCar, bridge, true); // Passes PedestrianBridge
        Physics2D.IgnoreLayerCollision(npcCar, triggerZone, false);

        // Static / Trigger self-ignores
        Physics2D.IgnoreLayerCollision(wallPillar, wallPillar, true);
        Physics2D.IgnoreLayerCollision(wallPillar, bridge, true);
        Physics2D.IgnoreLayerCollision(wallPillar, triggerZone, true);
        Physics2D.IgnoreLayerCollision(bridge, bridge, true);
        Physics2D.IgnoreLayerCollision(bridge, triggerZone, true);
        Physics2D.IgnoreLayerCollision(triggerZone, triggerZone, true);

        var physicsAsset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/Physics2DSettings.asset");
        if (physicsAsset != null && physicsAsset.Length > 0)
        {
            EditorUtility.SetDirty(physicsAsset[0]);
        }
    }

    private static void ConfigureBuildSettings()
    {
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene("Assets/Scenes/MainGame.unity", true)
        };
    }
}
