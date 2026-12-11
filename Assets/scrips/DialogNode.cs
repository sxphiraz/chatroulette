using UnityEngine;

[CreateAssetMenu(fileName = "DialogueLine", menuName = "VN/DialogueLine")]
public class DialogueNode : ScriptableObject
{
    public enum Speaker { Partner, You, System }

    [Header("Wie praat er")]
    public Speaker speaker;

    [Header("Eén zin (als je geen burst hieronder gebruikt)")]
    [TextArea] public string text;

    [Header("Meerdere berichten achter elkaar")]
    public string[] burstMessages;

    [Header("Zijn webcamfoto veranderen als deze node begint (mag leeg)")]
    public Sprite partnerSprite;

    [Header("Volgorde")]
    public bool isChoiceNode;
    public ChoiceOption[] choices;
    public DialogueNode nextNode;

    [Header("Bewijs (de screenshotknop gaat aan bij deze node)")]
    public bool evidenceWorthy;

    [Header("De speler typt zelf iets in (zoals haar naam)")]
    public bool isTextInputNode;
    public string inputStoreKey = "name";
    public string inputFallback = "cutie";
    public int inputMaxLength = 12;
}

[System.Serializable]
public class ChoiceOption
{
    public string choiceText;
    public DialogueNode leadsTo;
    public bool isCloseChatChoice;
    public bool isContinueChoice;
    public bool isReportChoice;
    public bool isTellSomeoneChoice;

    [Header("Wat deze keuze doet (allemaal optioneel)")]
    public string setFlag;
    public int suspicionChange;
    public string storeKey;
    public string storeValue;
    public bool hideFromChatLog;
}
