using System;
using UnityEngine;
using UnityEngine.Events;

public abstract class UIForm<T, ResultCode> : MonoBehaviour where ResultCode : Enum
{
    public T Data { get; protected set; }

    public UnityEvent<T> OnSubmit = new UnityEvent<T>();

    public virtual void SetData(T data)
    {
        this.Data = data;
    }

    public virtual void Submit()
        => OnSubmit.Invoke(Data);

    public virtual void Reset()
    {
    }

    public abstract ResultCode Validate();

}