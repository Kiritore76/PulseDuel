using UnityEngine;
using UnityEngine.UI;

namespace PulseDuel
{
    // 图形化 Q 槽：环形充能 + 通道剩余时间条，不显示 CD 数字。
    public sealed class AbilityHud : MonoBehaviour
    {
        VoidPassage passage;
        Image ring, icon, activeBar;
        Sprite ringSprite;
        Texture2D ringTexture;
        Text modeText;
        public float DisplayedCharge => ring != null ? ring.fillAmount : 0;
        public static AbilityHud Create(Transform parent, Font font)
        {
            var root = new GameObject("Q Ability Slot", typeof(RectTransform), typeof(Image), typeof(AbilityHud));
            root.transform.SetParent(parent, false);
            Place(root.GetComponent<RectTransform>(), new Vector2(288, 58), new Vector2(96, 112));
            root.GetComponent<Image>().color = new Color(.025f, .05f, .08f, .9f);
            root.GetComponent<Image>().raycastTarget = false;
            var hud = root.GetComponent<AbilityHud>(); hud.Build(font); return hud;
        }
        void Build(Font font)
        {
            const int size = 96;
            ringTexture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "Ability Ring", wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
            {
                float radius = (new Vector2(x + .5f, y + .5f) / size * 2 - Vector2.one).magnitude;
                float alpha = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.74f, .79f, radius)) *
                    (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.92f, .98f, radius)));
                ringTexture.SetPixel(x, y, new Color(1, 1, 1, alpha));
            }
            ringTexture.Apply(); ringSprite = Sprite.Create(ringTexture, new Rect(0, 0, size, size), new Vector2(.5f, .5f));
            var background = Image("Charge Track", new Vector2(10, 24), new Vector2(76, 76));
            background.sprite = ringSprite; background.color = new Color(.15f, .23f, .3f);
            ring = Image("Q Charge Ring", new Vector2(10, 24), new Vector2(76, 76));
            ring.sprite = ringSprite; ring.type = UnityEngine.UI.Image.Type.Filled;
            ring.fillMethod = UnityEngine.UI.Image.FillMethod.Radial360; ring.fillOrigin = 2; ring.fillClockwise = true;
            icon = Image("Portal Icon", new Vector2(33, 40), new Vector2(30, 44)); icon.sprite = ringSprite;
            var mode=new GameObject("Rift Form",typeof(RectTransform),typeof(Text));mode.transform.SetParent(transform,false);
            Place(mode.GetComponent<RectTransform>(),new Vector2(26,44),new Vector2(44,36));modeText=mode.GetComponent<Text>();modeText.font=font;modeText.fontSize=24;modeText.alignment=TextAnchor.MiddleCenter;modeText.raycastTarget=false;
            activeBar = Image("Passage Lifetime", new Vector2(8, 5), new Vector2(80, 4));
            var key = new GameObject("Ability Key", typeof(RectTransform), typeof(Text)); key.transform.SetParent(transform, false);
            Place(key.GetComponent<RectTransform>(), new Vector2(24, 8), new Vector2(48, 28));
            var text = key.GetComponent<Text>(); text.font = font; text.text = "Q"; text.fontSize = 20;
            text.alignment = TextAnchor.MiddleCenter; text.raycastTarget = false; text.color = Color.white;
        }
        public void Bind(VoidPassage skill) { passage = skill; Refresh(); }
        public void Refresh()
        {
            if (passage == null) return;
            ring.fillAmount = passage.ChargeProgress;
            var ready = new Color(.15f, .9f, 1);
            var state = passage.IsExitPhased || passage.IsTransiting || passage.IsAiming ? new Color(.7f, .4f, 1) :
                passage.CooldownRemaining > 0 ? new Color(.25f, .5f, .65f) : ready;
            ring.color = state; icon.color = state;
            modeText.text=passage.Direction==PassageDirection.Up?"^^":">>";modeText.color=state;
            activeBar.color = ready;
            activeBar.rectTransform.sizeDelta = new Vector2(80 * passage.LifetimeProgress, 4);
        }
        void Update() => Refresh();
        static void Place(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
            rect.anchoredPosition = position; rect.sizeDelta = size;
        }
        Image Image(string label, Vector2 position, Vector2 size)
        {
            var go = new GameObject(label, typeof(RectTransform), typeof(Image)); go.transform.SetParent(transform, false);
            Place(go.GetComponent<RectTransform>(), position, size);
            var result = go.GetComponent<Image>(); result.raycastTarget = false; return result;
        }
        void OnDestroy() { if (ringSprite != null) Destroy(ringSprite); if (ringTexture != null) Destroy(ringTexture); }
    }
}
