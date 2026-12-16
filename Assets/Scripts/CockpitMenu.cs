using UnityEngine;

public sealed class CockpitMenu
{
    // Этот слой оставляю видимым после затемнения.
    public const int RenderLayer = 31;
    private readonly Transform root;
    private readonly TextMesh title;
    private readonly TextMesh first;
    private readonly TextMesh second;
    private readonly TextMesh note;
    private readonly Color selected = new Color32(128, 232, 255, 255);
    private readonly Color idle = new Color32(174, 191, 224, 255);

    public CockpitMenu(Transform ship)
    {
        root = new GameObject("Меню в кабине").transform;
        root.SetParent(ship, false);
        var panel = CanyonScene.Surface("Панель VR", 0x11162c, true);
        CanyonScene.Box("Фон меню", root, new Vector3(0f, 0f, 0.02f),
            new Vector3(1.48f, 0.73f, 0.018f), panel);
        title = Label("Заголовок", 0.235f, 0.094f);
        first = Label("Первый пункт", 0.058f, 0.075f);
        second = Label("Второй пункт", -0.07f, 0.075f);
        note = Label("Подсказка", -0.235f, 0.048f);
        root.gameObject.layer = RenderLayer;
        foreach (Transform child in root)
            child.gameObject.layer = RenderLayer;
        root.gameObject.SetActive(false);
    }

    public void Show(bool visible, string heading, string optionA, string optionB, string hint, int selection)
    {
        root.gameObject.SetActive(visible);
        if (!visible)
            return;

        title.text = heading;
        first.text = (selection == 0 ? "> " : "") + optionA;
        first.color = selection == 0 ? selected : idle;
        second.text = string.IsNullOrEmpty(optionB) ? "" : (selection == 1 ? "> " : "") + optionB;
        second.color = selection == 1 ? selected : idle;
        note.text = hint;
    }

    public void Place(Camera view)
    {
        Vector3 heading = view.transform.forward;
        heading.y = 0f;
        if (heading.sqrMagnitude < 0.001f)
            heading = root.parent.forward;
        heading.Normalize();
        root.SetPositionAndRotation(view.transform.position + heading * 1.65f,
            Quaternion.LookRotation(heading, Vector3.up));
    }

    private TextMesh Label(string name, float height, float size)
    {
        var item = new GameObject(name).AddComponent<TextMesh>();
        item.transform.SetParent(root, false);
        item.transform.localPosition = new Vector3(0f, height, 0f);
        item.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        item.GetComponent<MeshRenderer>().sharedMaterial = item.font.material;
        item.anchor = TextAnchor.MiddleCenter;
        item.alignment = TextAlignment.Center;
        item.fontSize = 64;
        item.characterSize = size * (10f / item.fontSize);
        item.color = idle;
        return item;
    }
}
