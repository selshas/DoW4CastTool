using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Il2CppInterop.Runtime;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DoW4CastTool.Mod;

/// <summary>
/// Creates the UIElements of a UI exported by the Overlay project, and sets their fields from its bindings (the JSON its ModUIBindings
/// writes). A script or a field the mod has no counterpart of is skipped.
/// </summary>
public class UIBinder
{
    private const string ExportFolder = "Assets/ModExport"; // The Overlay project's (see its ModBundleExporter).

    // A script in the bindings, and the element standing in for it.
    private class Binding
    {
        public string Path;
        public JsonElement Fields;
        public UIElement Element;
    }

    private readonly JsonElement components; // The bindings of the whole exported UI.
    private readonly string rootPath; // The root's path in it: empty, or the cloned part's (see Clone).
    private readonly List<Binding> bindings = new List<Binding>();

    public Transform Root { get; }

    private UIBinder(Transform root, JsonElement components, string rootPath)
    {
        Root = root;
        this.components = components;
        this.rootPath = rootPath;

        foreach (var component in components.EnumerateArray())
            AddBinding(component);

        bindings.ForEach(SetFields); // Once every element exists: they refer to each other.
        bindings.ForEach(binding => binding.Element.Initialize());

        return;
    }

    /// <summary>
    /// Creates an exported UI, inactive as it was exported.
    /// </summary>
    public static UIBinder Create(string name, Transform parent = null)
    {
        var prefab = ModAssets.Load<GameObject>($"{ExportFolder}/{name}.prefab");
        var bindingsAsset = ModAssets.Load<TextAsset>($"{ExportFolder}/{name}.json");
        using var document = JsonDocument.Parse(bindingsAsset.text);

        var root = Object.Instantiate(prefab, parent, false);

        return new UIBinder(root.transform, document.RootElement.GetProperty("components").Clone(), "");
    }

    /// <summary>
    /// Clones the element's object with its elements, under the same parent. Returns the clone's element.
    /// The object's children must be as exported: none added, removed or moved.
    /// </summary>
    public T Clone<T>(T element) where T : UIElement
    {
        var path = bindings.Find(binding => binding.Element == element).Path;
        var clone = Object.Instantiate(element.GameObject, element.Transform.parent, false);

        return new UIBinder(clone.transform, components, path).Get<T>();
    }

    /// <summary>
    /// Returns the first element of the type.
    /// </summary>
    public T Get<T>() where T : UIElement
        => bindings.Select(binding => binding.Element).OfType<T>().First();

    /// <summary>
    /// Returns the element of the type on the object, or null.
    /// </summary>
    public T Find<T>(Transform transform) where T : UIElement
        => bindings.Select(binding => binding.Element).OfType<T>().FirstOrDefault(element => element.Transform == transform);

    /// <summary>
    /// Creates the element of a script under the root, when the mod has a class of its name.
    /// </summary>
    private void AddBinding(JsonElement component)
    {
        var typeName = component.GetProperty("type").GetString();
        var type = typeof(UIElement).Assembly.GetType($"{typeof(UIElement).Namespace}.{typeName}");
        var path = component.GetProperty("path").GetString();
        if (type == null || !type.IsSubclassOf(typeof(UIElement)) || !IsUnderRoot(path))
            return;

        var element = (UIElement)Activator.CreateInstance(type);
        element.Binder = this;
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
    /// Sets the element's public fields of the script's field names.
    /// </summary>
    private void SetFields(Binding binding)
    {
        foreach (var property in binding.Fields.EnumerateObject())
        {
            var field = binding.Element.GetType().GetField(property.Name);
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
    /// Null for an object outside the root.
    /// </summary>
    private object ToReference(JsonElement reference, Type type)
    {
        if (reference.TryGetProperty("asset", out var assetPath))
            return ModAssets.Load(assetPath.GetString(), type);

        var path = reference.GetProperty("object").GetString();
        if (!IsUnderRoot(path))
            return null;

        if (typeof(UIElement).IsAssignableFrom(type))
            return bindings.Find(binding => (binding.Path == path) && type.IsInstanceOfType(binding.Element))?.Element;

        var gameObject = FindObject(path).gameObject;
        if (type == typeof(GameObject))
            return gameObject;

        var component = gameObject.GetComponent(Il2CppType.From(type));

        return Activator.CreateInstance(type, component.Pointer); // The component, seen as the type (GetComponent returns a plain Component).
    }

    /// <summary>
    /// Returns whether the path is the root's, or of an object under it.
    /// </summary>
    private bool IsUnderRoot(string path)
        => rootPath == "" || path == rootPath || path.StartsWith($"{rootPath}/");

    /// <summary>
    /// Returns the object at the path under the root: child indices.
    /// </summary>
    private Transform FindObject(string path)
    {
        var current = Root;
        foreach (var index in path.Substring(rootPath.Length).Split('/', StringSplitOptions.RemoveEmptyEntries))
            current = current.GetChild(int.Parse(index));

        return current;
    }
}
