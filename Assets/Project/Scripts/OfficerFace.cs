using UnityEngine;

public enum OfficerExpression
{
    Neutral,
    Friendly,
    Fading,
    Faint,
    Smirk,
    Wide,
    Held,
    Creepy,
}

[DefaultExecutionOrder(1000)]
[DisallowMultipleComponent]
public sealed class OfficerFace : MonoBehaviour
{
    [SerializeField]
    private SkinnedMeshRenderer face;

    [SerializeField, Min(0.01f)]
    private float defaultDuration = 1.2f;

    [SerializeField, Range(0.5f, 3f)]
    private float intensity = 1f;

    private const int ExprCount = 17;

    private static readonly string[] ShapeNames =
    {
        "mouthSmileLeft",
        "mouthSmileRight",
        "mouthStretchLeft",
        "mouthStretchRight",
        "mouthDimpleLeft",
        "mouthDimpleRight",
        "cheekSquintLeft",
        "cheekSquintRight",
        "eyeSquintLeft",
        "eyeSquintRight",
        "eyeWideLeft",
        "eyeWideRight",
        "browInnerUp",
        "browOuterUpRight",
        "browDownLeft",
        "mouthPressLeft",
        "mouthPressRight",
        "eyeLookOutLeft",
        "eyeLookInLeft",
        "eyeLookOutRight",
        "eyeLookInRight",
    };

    private int[] indices;
    private float[] current;
    private float[] from;
    private float[] to;
    private float elapsed;
    private float duration;
    private bool moving;

    private void Awake()
    {
        if (!face)
            face = FindFaceRenderer();
        if (!face || !face.sharedMesh)
        {
            Debug.LogWarning("OfficerFace: SkinnedMeshRenderer wajah tidak ketemu.", this);
            enabled = false;
            return;
        }

        indices = new int[ShapeNames.Length];
        current = new float[ShapeNames.Length];
        from = new float[ShapeNames.Length];
        to = new float[ShapeNames.Length];

        for (int i = 0; i < ShapeNames.Length; i++)
        {
            indices[i] = face.sharedMesh.GetBlendShapeIndex(ShapeNames[i]);
            if (indices[i] < 0)
                Debug.LogWarning("OfficerFace: shape tidak ada: " + ShapeNames[i], this);
        }
    }

    private SkinnedMeshRenderer FindFaceRenderer()
    {
        SkinnedMeshRenderer[] renderers = GetComponentsInChildren<SkinnedMeshRenderer>(true);
        foreach (SkinnedMeshRenderer r in renderers)
            if (r.name == "AvatarHead")
                return r;
        return renderers.Length > 0 ? renderers[0] : null;
    }

    private void LateUpdate()
    {
        if (moving)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            for (int i = 0; i < current.Length; i++)
                current[i] = Mathf.Lerp(from[i], to[i], t);
            if (elapsed >= duration)
                moving = false;
        }

        for (int i = 0; i < indices.Length; i++)
            if (indices[i] >= 0)
                face.SetBlendShapeWeight(indices[i], current[i]);
    }

    private void Begin(float[] target, float time)
    {
        for (int i = 0; i < current.Length; i++)
        {
            from[i] = current[i];
            to[i] = target[i];
        }
        elapsed = 0f;
        duration = Mathf.Max(0.01f, time);
        moving = true;
    }

    public void SetExpression(OfficerExpression expression, float time = -1f)
    {
        if (indices == null)
            return;

        float[] target = new float[ShapeNames.Length];
        for (int i = ExprCount; i < target.Length; i++)
            target[i] = to[i];

        switch (expression)
        {
            case OfficerExpression.Friendly:
                Set(target, "mouthSmileLeft", 55);
                Set(target, "mouthSmileRight", 55);
                Set(target, "cheekSquintLeft", 22);
                Set(target, "cheekSquintRight", 22);
                Set(target, "eyeSquintLeft", 12);
                Set(target, "eyeSquintRight", 12);
                break;
            case OfficerExpression.Fading:
                Set(target, "mouthSmileLeft", 25);
                Set(target, "mouthSmileRight", 25);
                Set(target, "cheekSquintLeft", 6);
                Set(target, "cheekSquintRight", 6);
                break;
            case OfficerExpression.Faint:
                Set(target, "mouthSmileLeft", 45);
                Set(target, "mouthSmileRight", 45);
                Set(target, "mouthDimpleLeft", 20);
                Set(target, "mouthDimpleRight", 20);
                Set(target, "eyeWideLeft", 40);
                Set(target, "eyeWideRight", 40);
                break;
            case OfficerExpression.Smirk:
                Set(target, "mouthSmileLeft", 130);
                Set(target, "mouthSmileRight", 35);
                Set(target, "mouthStretchLeft", 50);
                Set(target, "mouthDimpleLeft", 70);
                Set(target, "eyeWideLeft", 60);
                Set(target, "eyeWideRight", 60);
                Set(target, "browOuterUpRight", 55);
                Set(target, "browDownLeft", 30);
                break;
            case OfficerExpression.Wide:
                Set(target, "mouthSmileLeft", 160);
                Set(target, "mouthSmileRight", 160);
                Set(target, "mouthStretchLeft", 70);
                Set(target, "mouthStretchRight", 70);
                Set(target, "mouthDimpleLeft", 50);
                Set(target, "mouthDimpleRight", 50);
                Set(target, "eyeWideLeft", 100);
                Set(target, "eyeWideRight", 100);
                break;
            case OfficerExpression.Held:
                Set(target, "mouthSmileLeft", 110);
                Set(target, "mouthSmileRight", 110);
                Set(target, "mouthStretchLeft", 45);
                Set(target, "mouthStretchRight", 45);
                Set(target, "eyeWideLeft", 100);
                Set(target, "eyeWideRight", 100);
                Set(target, "browInnerUp", 40);
                break;
            case OfficerExpression.Creepy:
                Set(target, "mouthSmileLeft", 190);
                Set(target, "mouthSmileRight", 190);
                Set(target, "mouthStretchLeft", 90);
                Set(target, "mouthStretchRight", 90);
                Set(target, "mouthDimpleLeft", 80);
                Set(target, "mouthDimpleRight", 80);
                Set(target, "eyeWideLeft", 120);
                Set(target, "eyeWideRight", 120);
                Set(target, "browInnerUp", 60);
                break;
        }

        for (int i = 0; i < ExprCount; i++)
            target[i] *= intensity;

        Begin(target, time < 0f ? defaultDuration : time);
    }

    public void SmileCreepy(float time = -1f) => SetExpression(OfficerExpression.Creepy, time);

    public void SnapSmile() => SetExpression(OfficerExpression.Creepy, 0.12f);

    public void ResetFace(float time = -1f) => SetExpression(OfficerExpression.Neutral, time);

    public void Glance(float side, float amount = 60f, float time = 0.5f)
    {
        if (indices == null)
            return;

        float[] target = new float[ShapeNames.Length];
        for (int i = 0; i < ExprCount; i++)
            target[i] = to[i];

        if (side < 0f)
        {
            Set(target, "eyeLookOutLeft", amount);
            Set(target, "eyeLookInRight", amount);
        }
        else if (side > 0f)
        {
            Set(target, "eyeLookInLeft", amount);
            Set(target, "eyeLookOutRight", amount);
        }

        Begin(target, time);
    }

    public void ResetGaze(float time = 0.4f) => Glance(0f, 0f, time);

    private void Set(float[] values, string shapeName, float weight)
    {
        for (int i = 0; i < ShapeNames.Length; i++)
            if (ShapeNames[i] == shapeName)
            {
                values[i] = weight;
                return;
            }
    }
}
