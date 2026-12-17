using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class HowToPlayPages : MonoBehaviour
{
    public TMP_Text body;
    public TMP_Text pageLabel;
    public Button prevButton;
    public Button nextButton;
    public string[] pageKeys = { "howto.page1", "howto.page2", "howto.page3" };

    int index;

    void Awake()
    {
        if (prevButton)
            prevButton.onClick.AddListener(Prev);
        if (nextButton)
            nextButton.onClick.AddListener(Next);
    }

    void OnEnable()
    {
        index = 0;
        Refresh();
        Loc.Changed += Refresh;
    }

    void OnDisable()
    {
        Loc.Changed -= Refresh;
    }

    void Prev()
    {
        if (index <= 0)
            return;
        index--;
        Refresh();
    }

    void Next()
    {
        if (index >= pageKeys.Length - 1)
            return;
        index++;
        Refresh();
    }

    void Refresh()
    {
        if (body)
            body.text = Loc.T(pageKeys[index]);
        if (pageLabel)
            pageLabel.text = (index + 1) + " / " + pageKeys.Length;
        if (prevButton)
            prevButton.interactable = index > 0;
        if (nextButton)
            nextButton.interactable = index < pageKeys.Length - 1;
    }
}
