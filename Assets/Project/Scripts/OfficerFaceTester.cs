using UnityEngine;

public class OfficerFaceTester : MonoBehaviour
{
    [SerializeField]
    private OfficerFace face;

    [SerializeField]
    private OfficerLipSync lipSync;

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1))
            face.SetExpression(OfficerExpression.Friendly, 0.6f);
        if (Input.GetKeyDown(KeyCode.Alpha2))
            face.SetExpression(OfficerExpression.Smirk, 0.6f);
        if (Input.GetKeyDown(KeyCode.Alpha3))
            face.SetExpression(OfficerExpression.Wide, 0.6f);
        if (Input.GetKeyDown(KeyCode.Alpha4))
            face.SetExpression(OfficerExpression.Creepy, 0.3f);
        if (Input.GetKeyDown(KeyCode.Alpha5))
            face.SetExpression(OfficerExpression.Neutral, 0.5f);
        if (Input.GetKeyDown(KeyCode.Alpha6))
            lipSync.Speak(3f);
        if (Input.GetKeyDown(KeyCode.Alpha7))
            lipSync.Stop();
    }
}
