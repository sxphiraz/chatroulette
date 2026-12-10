using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Maakt het bureaublad op de eindschermen speelbaar:
// klik op Recycle Bin / My Computer / chrome.exe en er opent een venstertje waarin je haar bestanden bekijkt.
public class DesktopExplorer : MonoBehaviour
{
    [Header("Andere scripts")]
    public ChatUIController chat;
    public ChatAudio chatAudio;

    [Header("Wanneer is het bureaublad te zien")]
    public GameObject[] desktopScreens;     // de eindschermen met het bureaublad als achtergrond
    public GameObject icons;                // de klikbare icoontjes (alleen aan als er een bureaublad te zien is)

    [Header("Icoontjes")]
    public Button recycleBinIcon;
    public Button myComputerIcon;
    public Button chromeIcon;

    [Header("Het venster")]
    public GameObject window;
    public TMP_Text windowTitle;
    public Button closeButton;
    public Button backButton;
    public RectTransform fileList;          // hier komen de bestanden in
    public TMP_FontAsset font;
    public TMP_Text textView;               // voor .txt-bestanden
    public RawImage imageView;              // voor .png- en .jpg-bestanden
    public TMP_Text imageCaption;

    [Header("Foto van haar kamer (voor IMG_2231.jpg)")]
    public Texture2D yourCamTexture;
    public Rect yourCamRect = new Rect(35, 162, 465, 347);

    [Header("Tekst in de bestanden")]
    [TextArea(4, 10)] public string diary = "11:47 pm\n\ncouldnt sleep so i went on chatroulette.\ntalked to this guy. he was nice at first.\n\nthen he said something about my room.\ni never showed him my room.\n\nim probably overthinking it.";
    [TextArea(2, 6)] public string homework = "math hw\n\n- pg 112, 1 to 20\n- due friday\n\n(havent started lol)";
    [TextArea(2, 6)] public string hiFile = "found ur computer too :)\n\nnice desktop btw";
    [TextArea(4, 10)] public string chromePage = "chatroulette.com\n\n>connected feel free to talk now\nPartner: hey {name}\nPartner: u left so fast\nPartner: i wasnt done talking";

    System.Action backAction;               // wat de terugknop nu doet
    List<GameObject> rows = new List<GameObject>();
    Texture2D cropped;                      // haar kamer, uitgeknipt (wordt maar één keer gemaakt)

    void Awake()
    {
        window.SetActive(false);
        recycleBinIcon.onClick.AddListener(OpenRecycleBin);
        myComputerIcon.onClick.AddListener(OpenMyComputer);
        chromeIcon.onClick.AddListener(OpenChrome);
        closeButton.onClick.AddListener(CloseWindow);
        backButton.onClick.AddListener(() => { if (backAction != null) backAction(); });
    }

    void Update()
    {
        // de icoontjes werken alleen als er een bureaublad-einde in beeld is
        bool desktopShowing = false;
        foreach (GameObject screen in desktopScreens)
            if (screen != null && screen.activeInHierarchy) desktopShowing = true;

        if (icons.activeSelf != desktopShowing)
        {
            icons.SetActive(desktopShowing);
            if (!desktopShowing) window.SetActive(false);
        }
    }

    // ---------- de mappen ----------

    void OpenRecycleBin()
    {
        Click();
        List<string> names = new List<string>();
        List<System.Action> actions = new List<System.Action>();

        // de echte screenshots die zij dit potje heeft gemaakt
        for (int i = 0; i < GameState.Shots.Count; i++)
        {
            Texture2D shot = GameState.Shots[i];
            string fileName = "screenshot_0" + (i + 1) + ".png";
            names.Add(fileName);
            actions.Add(() => ShowImage(fileName, shot, "proof"));
        }

        names.Add("chatlog.txt");
        actions.Add(() => ShowText("chatlog.txt", LastLines(chat.chatLogText.text, 9), OpenRecycleBin));

        names.Add("IMG_2231.jpg");
        actions.Add(() => ShowImage("IMG_2231.jpg", YourRoom(), "sent by: unknown"));

        ShowList("Recycle Bin", names, actions, null);
    }

    void OpenMyComputer()
    {
        Click();
        ShowList("My Computer",
            new List<string> { "Documents", "Downloads" },
            new List<System.Action> { OpenDocuments, OpenDownloads },
            null);
    }

    void OpenDocuments()
    {
        ShowList("My Computer > Documents",
            new List<string> { "diary.txt", "homework.txt" },
            new List<System.Action> {
                () => ShowText("diary.txt", diary, OpenDocuments),
                () => ShowText("homework.txt", homework, OpenDocuments) },
            OpenMyComputer);
    }

    void OpenDownloads()
    {
        ShowList("My Computer > Downloads",
            new List<string> { "chatroulette_setup.exe", "hi_" + GameState.Fill("{name}") + ".txt" },
            new List<System.Action> {
                () => ShowText("chatroulette_setup.exe", "this file is already installed.", OpenDownloads),
                () => ShowText("hi.txt", hiFile, OpenDownloads) },
            OpenMyComputer);
    }

    void OpenChrome()
    {
        Click();
        ShowText("chrome.exe", chromePage, null);
    }

    // ---------- dingen laten zien in het venster ----------

    // een lijst met klikbare bestanden
    void ShowList(string title, List<string> names, List<System.Action> actions, System.Action back)
    {
        OpenWindow(title, back);
        fileList.gameObject.SetActive(true);

        for (int i = 0; i < names.Count; i++)
        {
            System.Action action = actions[i];
            GameObject row = MakeRow(names[i], i);
            row.GetComponent<Button>().onClick.AddListener(() => { Click(); action(); });
        }
    }

    void ShowText(string title, string text, System.Action back)
    {
        OpenWindow(title, back);
        textView.gameObject.SetActive(true);
        textView.text = GameState.Fill(text);
    }

    void ShowImage(string title, Texture texture, string caption)
    {
        OpenWindow(title, OpenRecycleBin);
        imageView.gameObject.SetActive(true);
        imageView.texture = texture;
        imageCaption.text = caption;
    }

    void OpenWindow(string title, System.Action back)
    {
        window.SetActive(true);
        windowTitle.text = GameState.Fill(title);
        backAction = back;
        backButton.gameObject.SetActive(back != null);

        // weghalen wat er hiervoor in stond
        fileList.gameObject.SetActive(false);
        textView.gameObject.SetActive(false);
        imageView.gameObject.SetActive(false);
        foreach (GameObject r in rows) Destroy(r);
        rows.Clear();
    }

    void CloseWindow()
    {
        Click();
        window.SetActive(false);
    }

    // één klikbare regel in de bestandenlijst
    GameObject MakeRow(string label, int index)
    {
        GameObject row = new GameObject("row", typeof(RectTransform), typeof(Image), typeof(Button));
        row.transform.SetParent(fileList, false);
        RectTransform rt = row.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.sizeDelta = new Vector2(0f, 46f);
        rt.anchoredPosition = new Vector2(0f, -index * 50f);
        row.GetComponent<Image>().color = new Color(0.93f, 0.93f, 0.95f);

        GameObject textObj = new GameObject("text", typeof(RectTransform), typeof(TextMeshProUGUI));
        textObj.transform.SetParent(row.transform, false);
        RectTransform trt = textObj.GetComponent<RectTransform>();
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = new Vector2(14f, 0f);
        trt.offsetMax = new Vector2(-14f, 0f);
        TextMeshProUGUI t = textObj.GetComponent<TextMeshProUGUI>();
        t.font = font;
        t.fontSize = 30;
        t.color = new Color(0.12f, 0.12f, 0.14f);
        t.alignment = TextAlignmentOptions.MidlineLeft;
        t.text = label;
        t.raycastTarget = false;

        rows.Add(row);
        return row;
    }

    // haar webcam uit de achtergrondafbeelding knippen
    Texture2D YourRoom()
    {
        if (cropped != null) return cropped;
        RenderTexture rt = RenderTexture.GetTemporary(yourCamTexture.width, yourCamTexture.height);
        Graphics.Blit(yourCamTexture, rt);
        RenderTexture.active = rt;
        cropped = new Texture2D((int)yourCamRect.width, (int)yourCamRect.height, TextureFormat.RGB24, false);
        cropped.ReadPixels(yourCamRect, 0, 0);
        cropped.Apply();
        RenderTexture.active = null;
        RenderTexture.ReleaseTemporary(rt);
        return cropped;
    }

    // alleen het einde van een lange tekst, zodat het in het venster past
    string LastLines(string text, int count)
    {
        string[] lines = text.Split('\n');
        if (lines.Length <= count) return text;
        return "...\n" + string.Join("\n", lines, lines.Length - count, count);
    }

    void Click()
    {
        if (chatAudio != null) chatAudio.PlayClick();
    }
}
