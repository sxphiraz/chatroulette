using UnityEngine;

// Eén stukje van het gesprek (een "node").
// Je maakt ze in de Project-map via rechtermuisknop > Create > VN > DialogueLine.
// Elke node zegt wie er praat, wat er gezegd wordt en wat er daarna komt.
[CreateAssetMenu(fileName = "DialogueLine", menuName = "VN/DialogueLine")]
public class DialogueNode : ScriptableObject
{
    public enum Speaker { Partner, You, System }

    [Header("Wie praat er")]
    public Speaker speaker;

    [Header("Eén zin (als je geen burst hieronder gebruikt)")]
    [TextArea] public string text;

    // Tags die je aan het begin van een zin kunt zetten:
    // [ss]        = deze zin kun je screenshotten
    // [if:Flag]   = hij zegt deze zin alleen als die flag gezet is ([if:!Flag] = alleen als hij NIET gezet is)
    // [sys]       = een systeembericht, zoals ">stranger has disconnected"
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

// Eén keuzeknop bij een keuze-node
[System.Serializable]
public class ChoiceOption
{
    public string choiceText;
    public DialogueNode leadsTo;            // naar welke node deze keuze gaat
    public bool isCloseChatChoice;          // einde: chat sluiten
    public bool isContinueChoice;           // einde: stalker
    public bool isReportChoice;             // einde: rapporteren (banned of not enough proof)
    public bool isTellSomeoneChoice;        // einde: iemand appen (telefoon)

    [Header("Wat deze keuze doet (allemaal optioneel)")]
    public string setFlag;
    public int suspicionChange;
    public string storeKey;
    public string storeValue;
    public bool hideFromChatLog;
}
