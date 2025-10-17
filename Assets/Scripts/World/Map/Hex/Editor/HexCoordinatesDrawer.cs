#region

using UnityEditor;
using UnityEngine;
using World.Map.Hex;

#endregion

/// <summary>
///     HexCoordinates的自定义属性绘制器
///     让坐标在Inspector中以 (X, Y, Z) 格式显示
/// </summary>
[CustomPropertyDrawer(typeof(HexCoordinates))]
public class HexCoordinatesDrawer : PropertyDrawer
{
    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        // 提取x和z字段
        SerializedProperty xProp = property.FindPropertyRelative("x");
        SerializedProperty zProp = property.FindPropertyRelative("z");

        // 创建坐标对象
        HexCoordinates coordinates = new HexCoordinates(xProp.intValue, zProp.intValue);

        // 绘制前缀标签
        position = EditorGUI.PrefixLabel(position, label);

        // 绘制坐标内容(只读显示)
        GUI.Label(position, coordinates.ToString(), EditorStyles.label);
    }
}
