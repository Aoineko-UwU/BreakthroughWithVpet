using UnityEngine;

public sealed class LoadingPose : ScriptableObject
{
    public Sprite[] frames;
    public float[] times;
    public float duration;

    public Sprite Sample(float elapsed)
    {
        float time = elapsed % duration;
        int i = times.Length - 1;
        while (i > 0 && times[i] > time) --i;
        return frames[i];
    }
}
