using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Команди контекстного меню Assets > Montezuma > Object Types From Prefabs > ...: для кожного виділеного
/// у вікні Project префаба поруч із ним створюється один ассет ObjectTypeDef. Id типу утворюється з назви
/// префаба ("Red gem" стає "red_gem") і не змінюється після появи рівнів, тож назви префабів мають бути остаточними.
/// Скрипт лежить у папці з назвою Editor.
/// </summary>
public static class ObjectTypeCreator
{
    [MenuItem("Assets/Montezuma/Object Types From Prefabs/Pick ups")]
    private static void CreatePickUps()
    {
        Create(1, new Vector2Int(1, 1), false);
    }

    [MenuItem("Assets/Montezuma/Object Types From Prefabs/Objects")]
    private static void CreateObjects()
    {
        Create(2, new Vector2Int(1, 1), true);
    }

    [MenuItem("Assets/Montezuma/Object Types From Prefabs/Enemies")]
    private static void CreateEnemies()
    {
        Create(3, new Vector2Int(2, 2), true);
    }

    private static void Create(int tab, Vector2Int size, bool selectable)
    {
        foreach (UnityEngine.Object selectedObject in Selection.objects)
        {
            GameObject prefab = selectedObject as GameObject;
            if (prefab == null) continue;

            string prefabPath = AssetDatabase.GetAssetPath(prefab);
            if (string.IsNullOrEmpty(prefabPath)) continue;

            ObjectTypeDef def = ScriptableObject.CreateInstance<ObjectTypeDef>();
            def.typeId = prefab.name.Trim().ToLowerInvariant().Replace(' ', '_');
            def.tab = tab;
            def.size = size;
            def.selectable = selectable;
            def.prefab = prefab;
            def.parameters = new ParamDef[0];

            string folder = Path.GetDirectoryName(prefabPath).Replace('\\', '/');
            string assetPath = AssetDatabase.GenerateUniqueAssetPath(folder + "/" + prefab.name + " Type.asset");
            AssetDatabase.CreateAsset(def, assetPath);
        }

        AssetDatabase.SaveAssets();
    }
}
