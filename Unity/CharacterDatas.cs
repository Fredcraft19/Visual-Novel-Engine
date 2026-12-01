using System.Collections.Generic;
using UnityEngine;



[System.Serializable]
public class CharacterData
{
    // name of character
    public string name;
    // different states of character
    public List<SingleCharacter> versions;
}



[System.Serializable]
public class SingleCharacter
{
    private string _name = "_";
    // emotion the character is feeling
    public string emotion;
    public Sprite image;

    public Vector2 scaleOffset = new(1, 1);
    public Vector2 positionOffset = new(0, 0);

    public string Name() => _name;
    public void SetName(string newName)
    {
        _name = newName;
    }
}



[System.Serializable]
public class LiveCharacter
{
    // X offset calculated by CharacterDisplayManager
    public float offset;
    // character name
    public string name = null;
    // character image
    public Sprite image = null;
    // runtime game object
    public GameObject obj = null;

    [System.NonSerialized] public SingleCharacter data;

    public LiveCharacter(GameObject display, string _name, Sprite _image, SingleCharacter _data)
    {
        data = _data;
        name = _name;
        image = _image;

        obj = new GameObject(name, typeof(SpriteRenderer));

        // set sprite to the actual, correct sprite
        obj.GetComponent<SpriteRenderer>().sprite = image;
        // set parent to display (the caller of this should only ever be the display)
        obj.transform.SetParent(display.transform, false);
    }
}


