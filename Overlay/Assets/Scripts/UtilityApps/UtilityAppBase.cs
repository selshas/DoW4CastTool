//#define LOG_INPUTCMD

using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static GlobalInputSystem;
using DeviceType = GlobalInputSystem.DeviceType;

public abstract class UtilityAppBase : MonoBehaviour
{
    private bool isApplicationQuitting = false;

    public int ExclusionGroup = -1;

    public List<InputCommand> inputCmds;

    protected virtual void Start()
    {
        inputCmds = new List<InputCommand>();

        InitializeInputs();

        return;
    }

    public void RemoveAllInputCmds()
    {
#if UNITY_EDITOR && LOG_INPUTCMD
        Debug.Log($"[{name}] Clear all Add Input Commands");
#endif

        var inputCmds = this.inputCmds.GroupBy(x => x.DeviceType).SelectMany(x => x.ToArray()).Select(x => new { x.DeviceType, x.InputCode }).ToArray();
        foreach (var inputCmd in inputCmds)
            RemoveInputCmd(inputCmd.DeviceType, inputCmd.InputCode);

        return;
    }

    /// <summary>
    /// Remove Input Commands from this App, that are assigned to the given device and the code.
    /// </summary>
    public void RemoveInputCmd(DeviceType deviceType, uint inputCode)
    {
        var inputCmds = this.inputCmds.Where(x => x.DeviceType == deviceType && x.InputCode == inputCode).ToArray();
        foreach (var inputCmd in inputCmds)
            this.inputCmds.Remove(inputCmd);

        return;
    }

    public void AddInputCmd(DeviceType deviceType, uint inputCode, InputState stateCondition, InputCallback action)
    {
        var inputCmd = new InputCommand(deviceType, inputCode, stateCondition, action);
        inputCmds.Add(inputCmd);

#if UNITY_EDITOR && LOG_INPUTCMD
        Debug.Log($"[{name}] Add Input Command {deviceType}({inputCode}): {stateCondition}");
#endif

        var inputSys = GlobalInputSystem.Instance;
        if (!inputSys.RegisteredInput.TryGetValue(deviceType, out var inputs))
        {
            inputs = new List<uint>();
            inputSys.RegisteredInput.Add(deviceType, inputs);
            inputSys.InputStates.Add(deviceType, new Dictionary<uint, InputState>());
            inputSys.InputStates_prev.Add(deviceType, new Dictionary<uint, InputState>());

#if UNITY_EDITOR && LOG_INPUTCMD
            Debug.Log($"Device Added: {deviceType}");
#endif

            return;
        }

        if (!inputs.Contains(inputCode))
        {
            inputs.Add(inputCode);

            if (!inputSys.InputStates[deviceType].ContainsKey(inputCode))
                inputSys.InputStates[deviceType].Add(inputCode, InputState.Idle);

            if (!inputSys.InputStates_prev[deviceType].ContainsKey(inputCode))
                inputSys.InputStates_prev[deviceType].Add(inputCode, InputState.Idle);
        }

#if UNITY_EDITOR && LOG_INPUTCMD
        Debug.Log($"{this}.AddInputCmd: {deviceType} {inputCode} {stateCondition}");
#endif

        return;
    }

    protected virtual void Update()
    {
        if (!isActiveAndEnabled)
            return;

        ProcessInput();

        return;
    }

    /// <summary>
    /// Registers the app's inputs again when it is re-enabled (the global registrations may have been rebuilt meanwhile, e.g. a scene load).
    /// Its own commands are removed first: added again on top, each would run once more per press (e.g. F7's toggle undoing itself).
    /// </summary>
    protected virtual void OnEnable()
    {
        if (inputCmds == null)
            return;

        StartCoroutine(DelayedInit());

        IEnumerator DelayedInit()
        {
            yield return null;
            RemoveAllInputCmds();
            InitializeInputs();
        }
    }

    private void OnApplicationQuit()
    {
        isApplicationQuitting = true;
    }

    protected virtual void OnDestroy()
    {
        if (isApplicationQuitting)
            return;

        RemoveAllInputCmds();

        return;
    }

    private void ProcessInput()
    {
        var inputSys = GlobalInputSystem.Instance;
        foreach (var inputCommand in inputCmds)
        {
            var keyCode = inputCommand.InputCode;
            var inputStates = inputSys.InputStates[inputCommand.DeviceType];
            if (!inputStates.TryGetValue(keyCode, out var state))
                continue;

            if (state != inputCommand.StateCondition)
                continue;

            inputCommand.Callback(this);
        }

        return;
    }

    public abstract void InitializeInputs();
}