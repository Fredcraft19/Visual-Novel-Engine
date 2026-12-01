using System.Collections.Generic;
using UnityEngine;

public class CharacterDisplayManager : MonoBehaviour
{
    [Header("Dependencies")]
    [SerializeField]
    public List<CharacterData> characterPresets = new();

    [Header("Settings")]
    public float displayWidth = 6f;
    public float updateTime = 3f;
    public float updateSpeed = 8f;

    [Tooltip("The target height in world units that all character sprites should match.")]
    public float targetSpriteHeight = 5f;

    [Header("[READ-ONLY]")]
    public List<LiveCharacter> liveCharacters = new();
    public float pendingTime = 0f;

    public void Clear()
    {
        foreach (var x in liveCharacters)
        {
            if (x.obj != null) Destroy(x.obj);
        }
        liveCharacters.Clear();
    }

    private bool has(string name)
    {
        for (int i = 0; i < liveCharacters.Count; i++)
        {
            if (liveCharacters[i].name == name)
            {
                return true;
            }
        }
        return false;
    }

    private void ScaleSprites()
    {
        foreach (var character in liveCharacters)
        {
            if (character.obj == null) continue;

            SpriteRenderer sr = character.obj.GetComponent<SpriteRenderer>();
            if (sr == null || sr.sprite == null) continue;

            Vector2 spriteSize = sr.sprite.bounds.size;
            if (spriteSize.y <= 0f) continue;

            float baseScale = targetSpriteHeight / spriteSize.y;
            Vector2 scaleOffset = character.data != null ? character.data.scaleOffset : Vector2.one;

            character.obj.transform.localScale = new Vector3(
                baseScale * scaleOffset.x,
                baseScale * scaleOffset.y,
                1f
            );
        }
    }

    private void InitializeCharacters()
    {
        for (int i = 0; i < characterPresets.Count; i++)
        {
            string charName = characterPresets[i].name;
            for (int y = 0; y < characterPresets[i].versions.Count; y++)
            {
                characterPresets[i].versions[y].SetName(charName);
            }
        }
    }

    private void Start()
    {
        Clear();

        InitializeCharacters();

        if (characterPresets.Count == 0)
        {
            Debug.LogWarning("No character presets to show..");
        }

        VN.BindDisplay(this);

        ScaleSprites();

        UpdateDisplay();
    }

    private LiveCharacter GetLiveCharacter(string characterName)
    {
        foreach (var character in liveCharacters)
        {
            if (character.name == characterName)
            {
                return character;
            }
        }

        Debug.LogError($"Character with name '{characterName}' does not exist so it can't be changed");
        return null;
    }

    private void ChangeLiveCharacter(LiveCharacter liveCharacter, SingleCharacter newCharacter)
    {
        liveCharacter.image = newCharacter.image;
        liveCharacter.data = newCharacter; // keeps position/scale offsets in sync with the new version

        SpriteRenderer sr = liveCharacter.obj.GetComponent<SpriteRenderer>();
        if (sr != null) sr.sprite = newCharacter.image;
    }

    public void AddSprite(SingleCharacter ch, bool change = false)
    {
        if (ch == null)
        {
            Debug.LogError("Cannot add or change a null character");
            return;
        }

        string name = ch.Name();

        if (!change)
        {
            if (has(name))
            {
                Debug.LogError($"Cannot add a duplicate character: {name}");
                return;
            }

            LiveCharacter newCharacter = new(gameObject, name, ch.image, ch);
            liveCharacters.Add(newCharacter);
            Debug.Log("Added new character: " + name);
        }
        else
        {
            LiveCharacter update = GetLiveCharacter(name);
            if (update == null) return;

            ChangeLiveCharacter(update, ch);
            Debug.Log($"Changed character '{name}' to emotion '{ch.emotion}'");
        }

        ScaleSprites(); 
        UpdateDisplay();
    }

    public void RemoveSprite(string name)
    {
        if (!has(name))
        {
            Debug.LogError("Cannot remove a character that doesnt exist");
            return;
        }

        for (int i = 0; i < liveCharacters.Count; i++)
        {
            if (liveCharacters[i].name == name)
            {
                Debug.Log($"Removed character: {name}");
                if (liveCharacters[i].obj != null) Destroy(liveCharacters[i].obj);
                liveCharacters.RemoveAt(i);
                UpdateDisplay();
                return;
            }
        }

        Debug.Log($"Character with name {name} not found");
        UpdateDisplay();
    }

    // display positioning
    private void CalculateCharacterOffsets()
    {
        if (liveCharacters.Count == 0) return;
        float step = (displayWidth * 2) / (float)liveCharacters.Count;
        float current = -displayWidth + (step / 2f);

        for (int i = 0; i < liveCharacters.Count; i++)
        {
            liveCharacters[i].offset = current;
            current += step;
        }
    }

    private void LerpCharacterOffsets()
    {
        float t = 1f - Mathf.Exp(-updateSpeed * Time.deltaTime);

        for (int i = 0; i < liveCharacters.Count; i++)
        {
            var ch = liveCharacters[i];
            if (ch.obj == null) continue;

            Vector2 po = ch.data != null ? ch.data.positionOffset : Vector2.zero;

            Vector3 target = new Vector3(ch.offset + po.x, po.y, 0f);
            ch.obj.transform.localPosition =
                Vector3.Lerp(ch.obj.transform.localPosition, target, t);
        }
    }

    public void UpdateDisplay()
    {
        pendingTime += updateTime;
        CalculateCharacterOffsets();
    }

    private void Update()
    {
        if (pendingTime > 0.01f)
        {
            pendingTime -= Time.deltaTime;
        }

        ScaleSprites();
        LerpCharacterOffsets();
    }
}
