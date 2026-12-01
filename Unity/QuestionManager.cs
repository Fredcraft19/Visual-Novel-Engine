using System.Collections.Generic;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

public class QuestionManager : MonoBehaviour
{
    public GameObject optionTemplate;
    public Transform optionParent;
    public TextMeshPro questionLabel;
    [Tooltip("Leave empty to use Camera.main")]
    public Camera targetCamera;

    [FormerlySerializedAs("containerWidth")]
    [Tooltip("Total vertical space the options are spread over")]
    public float containerHeight = 4f;
    public float yOffset = 0f;

    private readonly List<GameObject> spawnedOptions = new();
    private TaskCompletionSource<string> tcs;
    private int armedFrame;

    void Start()
    {
        if (optionTemplate != null && optionTemplate.scene.IsValid())
            optionTemplate.SetActive(false);

        VN.BindQuestion(this);
        gameObject.SetActive(false);
    }

    private void CreateOptions(List<string> optionTexts)
    {
        Transform parent = optionParent != null ? optionParent : transform;
        float spacing = containerHeight / optionTexts.Count;

        for (int i = 0; i < optionTexts.Count; i++)
        {
            string option = optionTexts[i];

            GameObject o = Instantiate(optionTemplate, parent);
            o.SetActive(true);
            o.transform.localPosition = new Vector3(0f, yOffset + ((optionTexts.Count - 1) * 0.5f - i) * spacing, -0.1f);

            var comp = o.GetComponent<QuestionOptionButton>();
            comp.Set(option);

            if (!o.TryGetComponent(out QuestionOptionButton btn))
                btn = o.AddComponent<QuestionOptionButton>();

            btn.Set(option);
            btn.Clicked += OnOptionClicked;

            spawnedOptions.Add(o);
        }
    }

    private void OnOptionClicked(string option)
    {
        tcs?.TrySetResult(option);
    }

    void Update()
    {
        if (tcs == null || Time.frameCount <= armedFrame) return;

        var mouse = Mouse.current;
        if (mouse == null || !mouse.leftButton.wasPressedThisFrame) return;

        Camera cam = targetCamera != null ? targetCamera : Camera.main;
        if (cam == null) return;

        Ray ray = cam.ScreenPointToRay(mouse.position.ReadValue());
        if (Physics.Raycast(ray, out RaycastHit hit) &&
            hit.collider.TryGetComponent(out QuestionOptionButton btn))
        {
            btn.Click();
        }
    }

    private void ClearOptions()
    {
        foreach (var o in spawnedOptions)
            if (o != null) Destroy(o);
        spawnedOptions.Clear();
    }

    public async Task<string> AskQuestion(string question, List<string> optionTexts)
    {
        questionLabel.text = question;

        tcs = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        armedFrame = Time.frameCount;
        CreateOptions(optionTexts);

        string chosen = await tcs.Task;

        tcs = null;
        ClearOptions();
        return chosen;
    }
}