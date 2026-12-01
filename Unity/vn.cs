// Global manager of everything Visual Novel (VN) related
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Interpretation;
using UnityEngine;

public static class VN
{
    private static CharacterDisplayManager display;
    private static BackgroundDisplayManager bg;
    private static ChatboxManager chatbox;
    private static TransitionMask transition;
    private static QuestionManager question;
    private static List<CharacterData> presets;

    private static SingleCharacter find(string name, string emotion)
    {
        bool characterExists = false;
        for (int x = 0; x < presets.Count; x++)
        {
            if (presets[x].name == name)
            {
                characterExists = true;
                for (int y = 0; y < presets[x].versions.Count; y++)
                {
                    if (presets[x].versions[y].emotion == emotion)
                    {
                        return presets[x].versions[y];
                    }
                }
            }
        }

        if (!characterExists)
            Debug.LogError($"Character '{name}' not found in presets");
        else
            Debug.LogError($"Character '{name}' exists but has no emotion '{emotion}'");

        return null;
    }

    public static void BindQuestion(QuestionManager q)
    {
        question = q;
    }

    public static async Task<string> AskQuestion(QuestionNode questionData, List<string> options)
    {
        chatbox.gameObject.SetActive(false);
        question.gameObject.SetActive(true);

        string answer = await question.AskQuestion(questionData.question, options); 

        question.gameObject.SetActive(false);
        chatbox.gameObject.SetActive(true);

        return answer;
    }

    public static void Interpret(string fileName)
    {
        string script = null;
        try
        {
            script = File.ReadAllText(fileName);
        }
        catch (Exception e)
        {
            Debug.LogError($"File I/O Error while reading source file: '{fileName}'\nFull Error Log:\n{e}");
        }

        try
        {
            if (script != null)
                Interpretation.Caller.Interpret(script);
            else
                Debug.LogWarning($"Source file '{fileName}' read text is null. can't interpret");
        }
        catch (Exception e)
        {
            Debug.LogError($"Interpretation Error:\n{e}");
        }
    }

    public static void BindDisplay(CharacterDisplayManager _display)
    {
        display = _display;
        presets = display.characterPresets;
    }

    public static void BindTransition(TransitionMask mask)
    {
        transition = mask;
    }

    public static void BindBackgroundDisplay(BackgroundDisplayManager backgroundDisplay)
    {
        bg = backgroundDisplay;
    }

    public static void BindChatbox(ChatboxManager _chatbox)
    {
        chatbox = _chatbox;
    }

    public static async Task SetBackground(string name)
    {
        await transition.Mask();
        bg.ChangeBackground(name);
        await transition.Unmask();
    }

    public static void AddCharacter(string name, string emotion = "calm", bool change = false) // calm is the base one
    {
        var character = find(name, emotion);
        if (character == null) return; 

        display.AddSprite(character, change);
    }

    public static void RemoveCharacter(string name)
    {
        display.RemoveSprite(name);
    }

    public static void ClearCharacters()
    {
        display.Clear();
    }

    public static void UpdateChat(string speaker, string text)
    {
        chatbox.Chat(speaker, text);
    }

    public static void ClearChat()
    {
        chatbox.Clear();
    }

    // true while the chatbox is still typing out the current line
    public static bool IsChatTyping => chatbox != null && chatbox.IsTyping;

    // instantly finishes the current line
    public static void SkipChat()
    {
        chatbox.Skip();
    }
}
