using UnityEngine;
using UnityEngine.InputSystem;

public sealed class DebugSkipNight2 : MonoBehaviour
{
    [SerializeField]
    private ExpeditionQuest expeditionQuest;

    private void Awake()
    {
        if (!expeditionQuest)
            expeditionQuest = ExpeditionQuest.Instance;
    }

    private void Update()
    {
        if (Keyboard.current == null)
            return;

        if (!expeditionQuest)
            expeditionQuest = ExpeditionQuest.Instance;

        if (Keyboard.current.f7Key.wasPressedThisFrame)
        {
            if (expeditionQuest)
                expeditionQuest.DebugStartNight2AfterWork();
            else
                Debug.LogWarning("DebugSkipNight2: ExpeditionQuest tidak ditemukan.", this);
            return;
        }

        if (Keyboard.current.f8Key.wasPressedThisFrame)
        {
            if (expeditionQuest)
                expeditionQuest.DebugSkipNight2ToReturn();
            else
                Debug.LogWarning("DebugSkipNight2: ExpeditionQuest tidak ditemukan.", this);
            return;
        }

        if (!Keyboard.current.f9Key.wasPressedThisFrame)
            return;

        if (expeditionQuest)
            expeditionQuest.DebugStartNight2AtExpedition();
        else
            Debug.LogWarning("DebugSkipNight2: ExpeditionQuest tidak ditemukan.", this);
    }
}
