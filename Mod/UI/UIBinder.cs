using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using Il2CppInterop.Runtime;
using UnityEngine;

namespace DoW4CastTool.Mod;

/// <summary>
/// Creates the UIElements of a UI exported by the Overlay project, and sets their fields from its bindings (the JSON its ModUIBindings
/// writes). A script or a field the mod has no counterpart of is skipped.
/// </summary>
public class UIBinder
{
    // A script in the bindings, and the element standing in for it.
    private class Binding
    {
        public string Path;
        public JsonElement Fields;
        public UIElement Element;
    }

    private readonly Transform root;
    private readonly List<Binding> bindings = new List<Binding>();

    /// <summary>
    /// Binds the UI under the root, as it was exported: no child added, removed or moved yet.
    /// </summary>
    public UIBinder(Transform root, string bindingsJson)
    {
        this.root = root;

        using var document = JsonDocument.Parse(bindingsJson);
        foreach (var component in document.RootElement.GetProperty("components").EnumerateArray())
            AddBinding(component);

        bindings.ForEach(SetFields); // Once every element exists: they refer to each other.
        bindings.ForEach(binding => binding.Element.Initialize());

        return;
    }

    /// <summary>
    /// Returns the element of the type.
    /// </summary>
    public T Get<T>() where T : UIElement
        => bindings.Select(binding => binding.Element).OfType<T>().First();

    /// <summary>
    /// Creates the element of a script, when the mod has a class of its name.
    /// </summary>
    private void AddBinding(JsonElement component)
    {
        var typeName = component.GetProperty("type").GetString();
        var type = typeof(UIElement).Assembly.GetType($"{typeof(UIElement).Namespace}.{typeName}");
        if (type == null || !type.IsSubclassOf(typeof(UIElement)))
            return;

        var path = component.GetProperty("path").GetString();
        var element = (UIElement)Activator.CreateInstance(type);
        element.Transform = FindObject(path);

        bindings.Add(new Binding
        {
            Path = path,
            Fields = component.GetProperty("fields"),
            Element = element,
        });

        return;
    }

    /// <summary>
    /// Sets the element's fields of the script's field names.
    /// </summary>
    private void SetFields(Binding binding)
    {
        foreach (var property in binding.Fields.EnumerateObject())
        {
            var field = binding.Element.GetType().GetField(property.Name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (field == null || property.Value.ValueKind == JsonValueKind.Null)
                continue;

            field.SetValue(binding.Element, ToValue(property.Value, field.FieldType));
        }

        return;
    }

    /// <summary>
    /// Converts a value of the bindings to the type.
    /// </summary>
    private object ToValue(JsonElement value, Type type) => value.ValueKind switch
    {
        JsonValueKind.Null => null,
        JsonValueKind.Array => ToList(value, type),
        JsonValueKind.Object => ToReference(value, type),
        _ => value.Deserialize(type), // A number, a bool, a string, or an enum by its number.
    };

    /// <summary>
    /// Converts an array of the bindings to the list type (List{T}).
    /// </summary>
    private object ToList(JsonElement array, Type listType)
    {
        var list = (IList)Activator.CreateInstance(listType);
        var itemType = listType.GetGenericArguments()[0];
        foreach (var item in array.EnumerateArray())
            list.Add(ToValue(item, itemType));

        return list;
    }

    /// <summary>
    /// Finds what a reference of the bindings points to: an asset, an object of the UI, or the element or component on it.
    /// </summary>
    private object ToReference(JsonElement reference, Type type)
    {
        if (reference.TryGetProperty("asset", out var assetPath))
            return ModAssets.Load(assetPath.GetString(), type);

        var path = reference.GetProperty("object").GetString();
        if (type.IsSubclassOf(typeof(UIElement)))
            return bindings.Find(binding => (binding.Path == path) && type.IsInstanceOfType(binding.Element))?.Element;

        var gameObject = FindObject(path).gameObject;
        if (type == typeof(GameObject))
            return gameObject;

        var component = gameObject.GetComponent(Il2CppType.From(type));

        return Activator.CreateInstance(type, component.Pointer); // The component, seen as the type (GetComponent returns a plain Component).
    }

    /// <summary>
    /// Returns the object at the path: child indices from the root.
    /// </summary>
    private Transform FindObject(string path)
    {
        var current = root;
        foreach (var index in path.Split('/', StringSplitOptions.RemoveEmptyEntries))
            current = current.GetChild(int.Parse(index));

        return current;
    }
}
