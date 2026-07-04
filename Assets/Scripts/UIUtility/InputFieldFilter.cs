using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEngine;

[RequireComponent(typeof(TMP_InputField))]
public class InputFieldFilter : MonoBehaviour
{
    private TMP_InputField inputField;

    public enum InputFieldFilterType
    {
        None = -1,

        Alphabet = 0,

        Number = 10,

        Filename = 20,
    }

    private readonly List<char> InvalidFilenameChars = Path.GetInvalidFileNameChars().ToList();

    public InputFieldFilterType FilterType = InputFieldFilterType.None;

    private void Start()
    {
        inputField = GetComponent<TMP_InputField>();
        inputField.onValueChanged.AddListener(OnValueChanged);
        inputField.onValidateInput += OnValidateInput;
    }

    public char OnValidateInput(string value, int addedCharIndex, char addedChar)
    {
        switch (FilterType)
        {
            case InputFieldFilterType.Alphabet:
                if ((addedChar < 'A' && addedChar < 'a') || (addedChar > 'z' && addedChar > 'Z'))
                    return '\0';

                return addedChar;

            case InputFieldFilterType.Number:
                if (!char.IsNumber(addedChar))
                    return '\0';

                return addedChar;

            case InputFieldFilterType.Filename:
                if (InvalidFilenameChars.Contains(addedChar))
                    return '\0';

                return addedChar;

            default:
                return addedChar;
        }
    }
    public void OnValueChanged(string value)
    {

    }
}
