using System;
using System.Collections.Generic;

public class DraggableSystemManager : GlobalSingletonBehaviour<DraggableSystemManager>
{
    private Dictionary<Type, DraggableSystem> draggableSystems = new Dictionary<Type, DraggableSystem>();

    public void RegisterNewDraggableSystem(DraggableSystem draggableSystem)
    {
        draggableSystems.Add(draggableSystem.GetType(), draggableSystem);
    }

    public T GetSystem<T>() where T : DraggableSystem
        => (T)GetSystem(typeof(T));

    public DraggableSystem GetSystem(Type type)
    {
        if (!draggableSystems.TryGetValue(type, out var draggableSystem))
            throw new NullReferenceException($"Draggable system '{type.Name}' doesn't have instance in the current scene.");

        return draggableSystem;
    }
}
