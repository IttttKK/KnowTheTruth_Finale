using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// หน้าต่างลิสต์เสาวาร์ป (สร้างด้วยโค้ดเอง ไม่ต้องทำ UI ใน Editor) เปิดจาก WarpPillar
// โชว์ชื่อเสาที่เคยเปิดแล้ว คลิกชื่อ = วาร์ป (มี VFX ที่ตัวผู้เล่นตอนหายตัว และตอนโผล่ที่ปลายทาง)
public class WarpUI : MonoBehaviour
{
    private static WarpUI instance;
    public static WarpUI Instance
    {
        get
        {
            if (instance == null)
            {
                instance = new GameObject("WarpUI").AddComponent<WarpUI>();
            }
            return instance;
        }
    }

    [Tooltip("เวลาจากเริ่มเอฟเฟกต์จนตัวหายไปวาร์ป")]
    [SerializeField] private float departDelay = 0.55f;
    [Tooltip("เวลาหลังโผล่ก่อนกลับมาควบคุมได้")]
    [SerializeField] private float arriveDelay = 0.45f;

    private GameObject root;
    private TMP_Text messageText;
    private RectTransform listContent;
    private ScrollRect scroll;

    private WarpPillar currentPillar;
    private Player player;
    private bool isOpen;

    public static bool IsWarping { get; private set; }

    private void Awake()
    {
        instance = this;
        Build();
    }

    private void Build()
    {
        Canvas canvas = RuntimeUI.CreateCanvas("WarpCanvas", 60);
        canvas.transform.SetParent(transform, false);

        root = RuntimeUI.CreateFullScreenPanel(canvas.transform, "Dim", RuntimeUI.DimColor).gameObject;
        RectTransform panel = RuntimeUI.CreatePanel(root.transform, "Panel", new Vector2(640f, 720f), RuntimeUI.PanelColor);
        RuntimeUI.AddVerticalLayout(panel, 12f, 24f);

        RuntimeUI.CreateText(panel, "Warp", 46, TextAlignmentOptions.Center, RuntimeUI.Gold, 64f);
        RuntimeUI.CreateText(panel, "<size=80%>Respawn point set here. Choose a destination.</size>", 24,
            TextAlignmentOptions.Center, new Color(0.75f, 0.85f, 1f), 36f);

        listContent = CreateScrollList(panel);

        messageText = RuntimeUI.CreateText(panel, "", 24, TextAlignmentOptions.Center, new Color(1f, 0.9f, 0.5f), 32f);
        RuntimeUI.CreateButton(panel, "Close", Close, 56f);

        root.SetActive(false);
    }

    private RectTransform CreateScrollList(Transform parent)
    {
        RectTransform viewport = RuntimeUI.CreateRect(parent, "ListViewport", Vector2.zero, Vector2.one);
        RuntimeUI.AddLayoutElement(viewport.gameObject, -1f, 1f);
        viewport.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.15f);
        viewport.gameObject.AddComponent<RectMask2D>();

        RectTransform content = RuntimeUI.CreateRect(viewport, "Content", new Vector2(0f, 1f), new Vector2(1f, 1f));
        content.pivot = new Vector2(0.5f, 1f);
        content.sizeDelta = Vector2.zero;
        VerticalLayoutGroup layout = RuntimeUI.AddVerticalLayout(content, 10f, 8f);
        layout.childForceExpandHeight = false;
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewport;
        scroll.content = content;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 40f;
        return content;
    }

    private void Update()
    {
        if (isOpen && Input.GetKeyDown(KeyCode.Escape)) Close();
    }

    public void Open(WarpPillar from, Player user)
    {
        if (isOpen || IsWarping || user == null) return;
        if (GameManager.Instance != null && GameManager.Instance.IsModalOpen) return;

        currentPillar = from;
        player = user;
        messageText.text = "";

        isOpen = true;
        root.SetActive(true);
        GameManager.Instance?.OpenModal();
        Refresh();
    }

    public void Close()
    {
        if (!isOpen) return;
        isOpen = false;
        root.SetActive(false);
        GameManager.Instance?.CloseModal();
    }

    private void Refresh()
    {
        RuntimeUI.ClearChildren(listContent);
        scroll.verticalNormalizedPosition = 1f;

        List<WarpPillar> pillars = WarpPillar.GetActivated();
        if (pillars.Count <= 1)
        {
            RuntimeUI.CreateText(listContent, "<color=#9AA>No other warp pillars activated yet</color>", 26,
                TextAlignmentOptions.Center, null, 60f);
        }

        foreach (WarpPillar pillar in pillars)
        {
            WarpPillar captured = pillar;
            bool here = pillar == currentPillar;
            string sub = string.IsNullOrEmpty(pillar.AreaDescription) ? "" : $"\n<size=60%><color=#AAB>{pillar.AreaDescription}</color></size>";
            string label = here ? $"{pillar.DisplayName}  <color=#7FD3FF>(You are here)</color>{sub}" : $"{pillar.DisplayName}{sub}";

            Button button = RuntimeUI.CreateItemButton(listContent, label, null, () => WarpTo(captured), 72f, 28f);
            button.interactable = !here;
        }
    }

    private void WarpTo(WarpPillar target)
    {
        if (target == null || player == null || player.IsDead) return;
        Close();
        StartCoroutine(WarpRoutine(target, player));
    }

    private IEnumerator WarpRoutine(WarpPillar target, Player user)
    {
        IsWarping = true;
        GameManager gm = GameManager.Instance;
        gm?.SetEnablePlayer(false);
        user.SetInvincibleFor(departDelay + arriveDelay + 0.5f);

        // หายตัว
        Color departColor = currentPillar != null ? currentPillar.WarpColor : target.WarpColor;
        GameObject departPrefab = currentPillar != null ? currentPillar.WarpEffectPrefab : null;
        WarpVfx.Spawn(user.transform.position, departColor, departPrefab, 1f, user.transform);
        AudioManager.Play(Sfx.QuestAccepted);
        CameraFollow.Shake(0.08f, 0.3f);

        yield return new WaitForSeconds(departDelay);

        if (user == null || user.IsDead)
        {
            IsWarping = false;
            yield break;
        }

        // วาร์ป (กล้องจะตามทันทีเพราะระยะเกิน snapDistance)
        user.TeleportTo(target.SpawnPosition);
        user.transform.rotation = target.SpawnRotation;
        WarpVfx.Spawn(user.transform.position, target.WarpColor, target.WarpEffectPrefab, 1f, user.transform);
        AudioManager.Play(Sfx.QuestAccepted);

        // ปลายทางกลายเป็นจุดเกิดใหม่ + เซฟ
        target.SetAsRespawn(user, target.DisplayName);

        yield return new WaitForSeconds(arriveDelay);

        IsWarping = false;
        if (gm != null && !gm.IsGameEnded && !gm.IsModalOpen && !user.IsDead) gm.SetEnablePlayer(true);
    }
}
