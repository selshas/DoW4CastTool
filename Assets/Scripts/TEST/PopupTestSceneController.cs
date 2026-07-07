#if UNITY_EDITOR

using UnityEngine;
using UnityEngine.InputSystem;

public class PopupTestSceneController : MonoBehaviour
{
    void Update()
    {
        if (Keyboard.current.f1Key.wasPressedThisFrame)
        {
            var rnd = Random.Range(0, 100);
            PopupManager.Instance.ShowPopup<PopupMessage>(0, new PopupConfiguration()
            {
                Message = $"<color=\"red\">Test Popup {rnd}</color>",
                UsingBlocker = true,
                Lifetime = 1.0f,
            });
        }
        else if (Keyboard.current.f2Key.wasPressedThisFrame)
        {
            PopupManager.Instance.ShowPopup<PopupWindow>(0);
        }

        else if (Keyboard.current.f3Key.wasPressedThisFrame)
        {
            var rnd = Random.Range(0, 100);
            PopupManager.Instance.ShowPopup<PopupMessage>(1, new PopupConfiguration()
            {
                Message = $"<color=\"yellow\">Test Popup {rnd}</color>",
                UsingBlocker = true,
                Lifetime = 1.0f,
                Veiling = true,
            });
        }
        else if (Keyboard.current.f4Key.wasPressedThisFrame)
        {
            PopupManager.Instance.ShowPopup<PopupWindow>(1);
        }

    }
}

#endif