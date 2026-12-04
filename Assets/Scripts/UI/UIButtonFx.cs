/*********************************************************************************************
 * COMPONENT OF: every button made by UIKit.Button (added by the code)
 * REQUIRED DEPENDENCIES: Button, Image, UIKit (button pictures)
 * DESCRIPTION: Makes a button feel chunky: a little bigger when the mouse is over it, and
 *              pushed in (the text moves down) while you hold the mouse button on it.
 * AUTHOR: Ben Xiao (written with Claude)
 * VERSION: 1.1
 * VERSION 1.1: Renamed from PixelButton for the cartoon UI.
 *********************************************************************************************/
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class UIButtonFx : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    private Button button;
    private Image image;
    private RectTransform label;
    private Vector2 labelMin;
    private Vector2 labelMax;
    private bool over;
    private bool down;

    public void Setup(Button target, Image background)
    {
        button = target;
        image = background;
        Text text = GetComponentInChildren<Text>();
        if (text != null)
        {
            label = text.rectTransform;
            labelMin = label.offsetMin;
            labelMax = label.offsetMax;
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        over = true;
        Refresh();
        if (button == null || button.interactable)
            Sfx.Play("hover");
    }
    public void OnPointerExit(PointerEventData eventData) { over = false; down = false; Refresh(); }
    public void OnPointerDown(PointerEventData eventData) { down = true; Refresh(); }
    public void OnPointerUp(PointerEventData eventData) { down = false; Refresh(); }

    void OnDisable()
    {
        over = false;
        down = false;
        Refresh();
    }

    void Refresh()
    {
        if (image == null)
            return;
        bool active = button == null || button.interactable;
        bool pressed = down && active;
        image.sprite = pressed ? UIKit.ButtonDownSprite : UIKit.ButtonSprite;
        transform.localScale = over && active && !pressed ? new Vector3(1.03f, 1.03f, 1f) : Vector3.one;
        if (label != null)
        {
            Vector2 push = pressed ? new Vector2(0f, -3f) : Vector2.zero;
            label.offsetMin = labelMin + push;
            label.offsetMax = labelMax + push;
        }
    }
}
