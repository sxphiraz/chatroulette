using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

// Een onzichtbaar klikbaar vlak op haar webcam (een poster, de kast...).
// Muis erop = lichte markering, klikken = zij denkt erover na.
public class RoomHotspot : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    public RoomThoughts thoughts;
    [TextArea] public string thought;
    public int suspicionChange = -1;    // dingen opmerken maakt je voorzichtiger
    public string setFlag;              // zodat zijn zinnen erop kunnen reageren (bv. NoticedWindow)

    [HideInInspector] public bool noticed = false;

    Image highlight;

    void Awake()
    {
        highlight = GetComponent<Image>();
        SetHighlight(0f);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        SetHighlight(0.18f);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        SetHighlight(0f);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        thoughts.Notice(this);
    }

    void SetHighlight(float alpha)
    {
        highlight.color = new Color(1f, 1f, 1f, alpha);
    }
}
