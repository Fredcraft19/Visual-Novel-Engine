using System.Collections.Generic;
using UnityEngine;

public class BackgroundDisplayManager : MonoBehaviour
{
    public enum FitMode
    {
        Cover,   // fills the whole view, keeps aspect ratio, may crop edges
        Fit,     // whole image visible, keeps aspect ratio, may show bars
        Stretch  // fills the view exactly, distorts the image
    }

    [Header("Dependencies")]
    public List<BackgroundData> backgroundPresets = new();

    [Header("Settings")]
    public FitMode fitMode = FitMode.Cover;
    [Tooltip("Leave empty to use Camera.main")]
    public Camera targetCamera;

    [Header("[READ-ONLY]")]
    public GameObject bg = null;
    public SpriteRenderer sr;

    private float lastAspect;
    private float lastOrthoSize;
    private FitMode lastMode;

    private Sprite find(string name)
    {
        for (int i = 0; i < backgroundPresets.Count; i++)
        {
            if (backgroundPresets[i].name == name)
            {
                return backgroundPresets[i].sprite;
            }
        }

        Debug.LogError($"Background '{name}' not found");
        return null;
    }

    void Start()
    {
        gameObject.transform.position = new Vector3(0f, 0f, 1f); // behind everything

        bg = new GameObject("background", typeof(SpriteRenderer));
        bg.transform.SetParent(gameObject.transform, false);
        sr = bg.GetComponent<SpriteRenderer>();

        if (targetCamera == null) targetCamera = Camera.main;

        if (backgroundPresets.Count == 0)
            Debug.LogWarning("No backgrounds to use!");

        VN.BindBackgroundDisplay(this);
    }

    public void ChangeBackground(string name)
    {
        sr.sprite = find(name);
        ApplyScale();
    }

    void LateUpdate()
    {
        if (targetCamera == null || sr == null) return;

        if (targetCamera.aspect != lastAspect ||
            targetCamera.orthographicSize != lastOrthoSize ||
            fitMode != lastMode)
        {
            ApplyScale();
        }
    }

    private void ApplyScale()
    {
        if (sr == null || sr.sprite == null || targetCamera == null) return;

        lastAspect = targetCamera.aspect;
        lastOrthoSize = targetCamera.orthographicSize;
        lastMode = fitMode;

        float targetH = targetCamera.orthographicSize * 2f;
        float targetW = targetH * targetCamera.aspect;

        Vector2 size = sr.sprite.bounds.size;
        if (size.x <= 0f || size.y <= 0f) return;

        float scaleX = targetW / size.x;
        float scaleY = targetH / size.y;

        switch (fitMode)
        {
            case FitMode.Cover:
                scaleX = scaleY = Mathf.Max(scaleX, scaleY);
                break;
            case FitMode.Fit:
                scaleX = scaleY = Mathf.Min(scaleX, scaleY);
                break;
        }

        bg.transform.localScale = new Vector3(scaleX, scaleY, 1f);

        Vector3 center = sr.sprite.bounds.center;
        bg.transform.localPosition = new Vector3(-center.x * scaleX, -center.y * scaleY, 0f);
    }
}