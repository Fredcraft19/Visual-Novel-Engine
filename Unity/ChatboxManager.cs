using System.Collections;
using TMPro;
using UnityEngine;

public class ChatboxManager : MonoBehaviour
{
    public TextMeshPro speaker;
    public TextMeshPro speech;

    [Tooltip("measurement in ms")]
    public float perCharacterDelay = 15f;

    // true while the current line is still being typed out
    public bool IsTyping { get; private set; }

    private Coroutine routine;

    public void Clear()
    {
        StopTyping();
        speaker.text = "";
        speech.text = "";
        speech.maxVisibleCharacters = int.MaxValue;
    }

    void Start()
    {
        Clear();
        VN.BindChatbox(this);
    }

    void OnDisable()
    {
        StopTyping();
    }

    public void Chat(string _speaker, string _speech)
    {
        Debug.Log($"\"{_speaker}\" : \"{_speech}\"");

        StopTyping(); 

        speaker.text = _speaker;
        speech.text = _speech;
        speech.maxVisibleCharacters = 0;

        routine = StartCoroutine(Typing());
    }

    public void Skip()
    {
        if (!IsTyping) return;

        StopTyping();
        speech.maxVisibleCharacters = int.MaxValue;
    }

    private void StopTyping()
    {
        if (routine != null)
        {
            StopCoroutine(routine);
            routine = null;
        }
        IsTyping = false;
    }

    private IEnumerator Typing()
    {
        IsTyping = true;

        speech.ForceMeshUpdate();
        int total = speech.textInfo.characterCount;
        int shown = 0;
        float acc = 0f;

        while (shown < total)
        {
            acc += Time.deltaTime * 1000f;
            while (acc >= perCharacterDelay && shown < total)
            {
                acc -= perCharacterDelay;
                shown++;
            }
            speech.maxVisibleCharacters = shown;
            yield return null;
        }

        speech.maxVisibleCharacters = int.MaxValue;
        routine = null;
        IsTyping = false;
    }
}