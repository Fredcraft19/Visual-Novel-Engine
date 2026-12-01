using System;
using TMPro;
using UnityEngine;

public class QuestionOptionButton : MonoBehaviour
{
    public string option;
    public event Action<string> Clicked;
    public TextMeshPro text;

    public void Set(string o)
    {
        text.text = o;
        option = o;
    }
    public void Click() => Clicked?.Invoke(option);
}