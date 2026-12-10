using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// What the Inspectors of a UI's scripts hold, as JSON for the mod (its UIBinder reads it):
///   { "components": [ { "type": "ScreenCanvas", "path": "0/0", "fields": { "ExclusionGroup": 0, "ChunksRoot": { "object": "0/0/0/0" } } } ] }
/// An object is its path from the UI's root by child indices (names repeat), an asset { "asset": its project path }.
/// </summary>
public class ModUIBindings
{
    private readonly Transform root;
    private readonly JArray components = new JArray();

    public HashSet<string> AssetPaths { get; } = new HashSet<string>(); // The assets the scripts refer to.

    public ModUIBindings(Transform root, List<MonoBehaviour> scripts)
    {
        this.root = root;
        scripts.ForEach(AddComponent);

        return;
    }

    /// <summary>
    /// Returns the bindings as JSON.
    /// </summary>
    public string ToJson() => new JObject { ["components"] = components }.ToString();

    /// <summary>
    /// Adds a script's type, its place, and its fields.
    /// </summary>
    private void AddComponent(MonoBehaviour script)
    {
        var fields = new JObject();
        var property = new SerializedObject(script).GetIterator();
        for (var enterChildren = true; property.NextVisible(enterChildren); enterChildren = false)
        {
            if (property.name != "m_Script")
                fields[property.name] = ToJson(property);
        }

        components.Add(new JObject
        {
            ["type"] = script.GetType().Name,
            ["path"] = GetPath(script.transform),
            ["fields"] = fields,
        });

        return;
    }

    /// <summary>
    /// Returns the field's value. Null for none, or a kind the mod does not need (e.g. colours).
    /// </summary>
    private JToken ToJson(SerializedProperty property)
    {
        if (property.isArray && property.propertyType == SerializedPropertyType.Generic)
        {
            var elements = Enumerable.Range(0, property.arraySize)
                .Select(index => ToJson(property.GetArrayElementAtIndex(index)));

            return new JArray(elements);
        }

        switch (property.propertyType)
        {
            case SerializedPropertyType.Integer:
                return property.longValue;
            case SerializedPropertyType.Boolean:
                return property.boolValue;
            case SerializedPropertyType.Float:
                return property.floatValue;
            case SerializedPropertyType.String:
                return property.stringValue;
            case SerializedPropertyType.Enum:
                return property.intValue;
            case SerializedPropertyType.ObjectReference:
                return ToJson(property.objectReferenceValue);
            default:
                return JValue.CreateNull();
        }
    }

    /// <summary>
    /// Returns the reference to an object of the UI, or to an asset. Null for anything else.
    /// </summary>
    private JToken ToJson(Object target)
    {
        var transform = default(Transform);
        if (target is GameObject gameObject)
            transform = gameObject.transform;
        else if (target is Component component)
            transform = component.transform;

        if (transform != null && transform.IsChildOf(root))
            return new JObject { ["object"] = GetPath(transform) };

        var assetPath = AssetDatabase.GetAssetPath(target);
        if (!assetPath.StartsWith("Assets/"))
            return JValue.CreateNull();

        AssetPaths.Add(assetPath);

        return new JObject { ["asset"] = assetPath };
    }

    /// <summary>
    /// Returns the object's path from the root by child indices; empty for the root.
    /// </summary>
    private string GetPath(Transform transform)
    {
        var indices = new List<int>();
        for (var current = transform; current != root; current = current.parent)
            indices.Insert(0, current.GetSiblingIndex());

        return string.Join("/", indices);
    }
}
