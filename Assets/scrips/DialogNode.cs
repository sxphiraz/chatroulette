using UnityEngine;

[CreateAssetMenu(fileName = "DialogueLine", menuName = "VN/DialogueLine")]
public class DialogueNode : ScriptableObject
{
    public enum Speaker { Partner, You, System }

    [Header("Who's talking (used if NOT using multi-message burst below)")]
    public Speaker speaker;

    [Header("Single line (used for 'You' lines, since those get typed out)")]
    [TextArea] public string text;

    [Header("Multiple messages in a row (used for his chat-spam style bursts)")]
    public string[] burstMessages;

    [Header("Swap his webcam picture when this node starts (optional)")]
    public Sprite partnerSprite;

    [Header("Flow")]
    public bool isChoiceNode;
    public ChoiceOption[] choices;
    public DialogueNode nextNode;

    [Header("Evidence (opens the screenshot window while this node plays)")]
    public bool evidenceWorthy;

    [Header("Player types something (like her name)")]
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

    [Header("What picking this does (all optional)")]
    public string setFlag;
    public int suspicionChange;
    public string storeKey;
    public string storeValue;
    public bool hideFromChatLog;
    public bool isReportChoice;
    public bool isTellSomeoneChoice;
}
   