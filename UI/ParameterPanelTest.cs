using UnityEngine;

/// <summary>
/// Показує параметри тестового об'єкта на панелі параметрів і виводить їх у лог при кожній зміні.
/// </summary>
public class ParameterPanelTest : MonoBehaviour
{
    [SerializeField] private ParameterPanel panel;
    [SerializeField] private ObjectTypeDef testType;

    private void Start()
    {
        EntityData entity = new EntityData { typeId = testType.typeId, param = testType.CreateDefaults() };
        panel.Changed += () => Debug.Log(JsonUtility.ToJson(entity.param));
        panel.Show(entity, testType);
    }
}
