using System.Threading.Tasks;
using UnityEngine;

public class TransitionMask : MonoBehaviour
{
    private SpriteRenderer self;

    [Tooltip("Seconds for a full fade")]
    public float duration = 0.5f;

    void Start()
    {
        self = GetComponent<SpriteRenderer>();

        VN.BindTransition(this);
    }

    public Task Mask() => Fade(self.color.a, 1f);
    public Task Unmask() => Fade(self.color.a, 0f);

    private async Task Fade(float from, float to)
    {
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float a = Mathf.Lerp(from, to, Mathf.Clamp01(t / duration));
            self.color = new Color(0f, 0f, 0f, a);
            await Task.Yield();
        }
        self.color = new Color(0f, 0f, 0f, to);
    }
}
