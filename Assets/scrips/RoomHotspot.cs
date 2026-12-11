using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class RoomHotspot : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    public RoomThoughts thoughts;
    [TextArea] public string thought;
    public int suspicionChange = -1;
    public string setFlag;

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
