using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(SerializedDictionary<,>))]
public class SerializedDictionaryDrawer : PropertyDrawer
{
	public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
	{
		float line = EditorGUIUtility.singleLineHeight + 2f;
		if (!property.isExpanded)
			return EditorGUIUtility.singleLineHeight;

		SerializedProperty keys = property.FindPropertyRelative("_keys");
		return line * (keys.arraySize + 2);
	}

	public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
	{
		SerializedProperty keys = property.FindPropertyRelative("_keys");
		SerializedProperty values = property.FindPropertyRelative("_values");
		if (keys.arraySize != values.arraySize)
			values.arraySize = keys.arraySize;

		float line = EditorGUIUtility.singleLineHeight;
		Rect row = new Rect(position.x, position.y, position.width, line);
		property.isExpanded = EditorGUI.Foldout(row, property.isExpanded, label, true);
		if (!property.isExpanded)
			return;

		EditorGUI.indentLevel++;
		for (int i = 0; i < keys.arraySize; i++)
		{
			row.y += line + 2f;
			float removeWidth = 22f;
			Rect keyRect = new Rect(row.x, row.y, row.width * 0.4f, line);
			Rect valueRect = new Rect(keyRect.xMax + 4f, row.y, row.width - keyRect.width - removeWidth - 8f, line);
			Rect removeRect = new Rect(row.xMax - removeWidth, row.y, removeWidth, line);

			EditorGUI.PropertyField(keyRect, keys.GetArrayElementAtIndex(i), GUIContent.none, true);
			EditorGUI.PropertyField(valueRect, values.GetArrayElementAtIndex(i), GUIContent.none, true);
			if (GUI.Button(removeRect, "-"))
			{
				keys.DeleteArrayElementAtIndex(i);
				values.DeleteArrayElementAtIndex(i);
				break;
			}
		}

		row.y += line + 2f;
		if (GUI.Button(row, "Add"))
		{
			keys.arraySize++;
			values.arraySize++;
		}

		EditorGUI.indentLevel--;
	}
}
