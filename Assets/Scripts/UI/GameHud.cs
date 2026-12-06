using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace PulseDuel
{
    // 自动创建输入模块与武器选择按钮，无需手动拖拽 UI 引用。
    [DefaultExecutionOrder(300)]
    public sealed class GameHud : MonoBehaviour
    {
        RoundManager game;
        Health boundHealth;
        Armor boundArmor;
        Rifle boundWeapon;
        Canvas canvas;
        Font font;
        Text healthText, ammoText, statusText, titleText, roundText, hitMarker, damageText, armorText, rechargeText;
        GameObject overlay, crosshair, selector, scope,oneX;
        Image damageTint, healthFill, armorFill;
        Text passageText,blockedText;
        Image passageTint;
        AbilityHud abilityHud;
        Color damageColor;
        float damageAlpha, hitUntil, damageUntil, crosshairKick, movementSpread;
        RectTransform[] crosshairArms;
        public Vector2 ReticleOffset => crosshair!=null?crosshair.GetComponent<RectTransform>().anchoredPosition:Vector2.zero;
        Texture2D vignetteTexture;
        Sprite vignetteSprite;
        public float LastDamageShown { get; private set; }
        public bool LastHitWasKill { get; private set; }
        public bool LastHitBrokeArmor { get; private set; }
        public HitRegion LastHitRegion { get; private set; }
        static readonly Color Cyan = new Color(.15f, .85f, 1);

        public void Bind(RoundManager manager)
        {
            Unsubscribe();
            game = manager;
            if (canvas == null) Build();
            abilityHud.Bind(game.Passage);
            boundHealth = game.PlayerHealth; boundWeapon = game.Weapon;
            boundArmor = boundHealth.Shield;
            boundHealth.DamageTaken += OnDamaged; boundWeapon.Shot += OnShot; boundWeapon.TargetHit += OnTargetHit;
            damageAlpha = 0; hitUntil = 0; damageUntil = 0; crosshairKick = 0; movementSpread = 0;
            LastDamageShown = 0; LastHitWasKill = false; LastHitBrokeArmor = false;
            crosshair.GetComponent<RectTransform>().anchoredPosition=Vector2.zero;
            LastHitRegion = HitRegion.Body;
        }
        void Build()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var root = new GameObject("Pulse Duel HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(transform, false);
            canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720); scaler.matchWidthOrHeight = .5f;
            var parent = root.transform;
            abilityHud = AbilityHud.Create(parent, font);
            ImageRect("Health Plate", parent, new Vector2(0, 0), new Vector2(26, 58), new Vector2(230, 127), new Color(.025f, .05f, .08f, .85f));
            healthText = Label("Health", parent, new Vector2(0, 0), new Vector2(40, 68), new Vector2(200, 40), 27, TextAnchor.MiddleLeft);
            healthFill = ImageRect("Health Fill", parent, new Vector2(0, 0), new Vector2(40, 65), new Vector2(190, 4), new Color(1, .4f, .25f));
            armorText = Label("Armor", parent, new Vector2(0, 0), new Vector2(40, 140), new Vector2(205, 32), 24, TextAnchor.MiddleLeft);
            armorFill = ImageRect("Armor Fill", parent, new Vector2(0, 0), new Vector2(40, 132), new Vector2(190, 7), Cyan);
            rechargeText = Label("Armor Recharge", parent, new Vector2(0, 0), new Vector2(40, 109), new Vector2(205, 23), 14, TextAnchor.MiddleLeft);
            ammoText = Label("Ammo", parent, new Vector2(1, 0), new Vector2(-295, 62), new Vector2(265, 50), 31, TextAnchor.MiddleRight);
            var help = Label("Controls", parent, new Vector2(.5f, 0), new Vector2(-570, 14), new Vector2(1140, 32), 14, TextAnchor.MiddleCenter);
            help.text = "WASD MOVE   SHIFT SPRINT   CTRL CROUCH   SPACE JUMP   LMB FIRE   R RELOAD   WHEEL KNIFE/GUN   ESC MENU   F11 FULLSCREEN";
            passageText = Label("Void Passage Hint", parent, new Vector2(.5f, 0), new Vector2(-360, 52), new Vector2(720, 56), 16, TextAnchor.MiddleCenter);
            passageText.color = Cyan;
            roundText = Label("Round", parent, new Vector2(0, 1), new Vector2(28, -62), new Vector2(400, 40), 20, TextAnchor.MiddleLeft);
            var brand = Label("Brand", parent, new Vector2(1, 1), new Vector2(-280, -62), new Vector2(250, 40), 24, TextAnchor.MiddleRight);
            brand.text = "PULSE / DUEL"; brand.color = Cyan;
            crosshair = new GameObject("Crosshair", typeof(RectTransform));
            crosshair.transform.SetParent(parent, false);
            Place(crosshair.GetComponent<RectTransform>(), new Vector2(.5f, .5f), Vector2.zero, Vector2.zero);
            ImageRect("Left", crosshair.transform, Vector2.zero, new Vector2(-13, -1), new Vector2(8, 2), Color.white);
            ImageRect("Right", crosshair.transform, Vector2.zero, new Vector2(5, -1), new Vector2(8, 2), Color.white);
            ImageRect("Top", crosshair.transform, Vector2.zero, new Vector2(-1, 5), new Vector2(2, 8), Color.white);
            ImageRect("Bottom", crosshair.transform, Vector2.zero, new Vector2(-1, -13), new Vector2(2, 8), Color.white);
            crosshairArms = crosshair.GetComponentsInChildren<RectTransform>();
            blockedText=Label("Weapon Blocked",parent,new Vector2(.5f,.5f),new Vector2(-100,-75),new Vector2(200,55),23,TextAnchor.MiddleCenter);
            blockedText.text="×  BLOCKED";blockedText.color=new Color(1,.25f,.12f);
            hitMarker = Label("Hit Marker", parent, new Vector2(.5f, .5f), new Vector2(-24, -24), new Vector2(48, 48), 35, TextAnchor.MiddleCenter);
            hitMarker.text = "×"; hitMarker.color = Cyan;
            scope = new GameObject("Sniper Scope", typeof(RectTransform));
            scope.transform.SetParent(parent, false); Stretch(scope.GetComponent<RectTransform>());
            ImageRect("Scope Horizontal", scope.transform, new Vector2(.5f, .5f), new Vector2(-220, -1), new Vector2(440, 2), Color.black);
            ImageRect("Scope Vertical", scope.transform, new Vector2(.5f, .5f), new Vector2(-1, -220), new Vector2(2, 440), Color.black);
            var scopeLabel = Label("Scope Label", scope.transform, new Vector2(.5f, .5f), new Vector2(30, -60), new Vector2(200, 40), 16, TextAnchor.MiddleLeft);
            scopeLabel.text = "PULSE OPTICS / 3x"; scope.AddComponent<ScopeOverlay>();
            oneX=new GameObject("One X Reticle",typeof(RectTransform));oneX.transform.SetParent(parent,false);
            Place(oneX.GetComponent<RectTransform>(),new Vector2(.5f,.5f),Vector2.zero,Vector2.zero);
            ImageRect("Reflex red dot",oneX.transform,Vector2.zero,new Vector2(-2,-2),new Vector2(4,4),new Color(1,.12f,.055f));
            damageTint = ImageRect("Damage Tint", parent, Vector2.zero, Vector2.zero, Vector2.zero, Color.clear);
            Stretch(damageTint.rectTransform);
            BuildVignette();
            passageTint = ImageRect("Void Transit", parent, Vector2.zero, Vector2.zero, Vector2.zero, Color.clear);
            Stretch(passageTint.rectTransform);
            overlay = ImageRect("Result Overlay", parent, Vector2.zero, Vector2.zero, Vector2.zero, new Color(.015f, .03f, .055f, .87f)).gameObject;
            Stretch(overlay.GetComponent<RectTransform>());
            titleText = Label("State Title", overlay.transform, new Vector2(.5f, .5f), new Vector2(-400, 15), new Vector2(800, 90), 58, TextAnchor.MiddleCenter);
            statusText = Label("State Help", overlay.transform, new Vector2(.5f, .5f), new Vector2(-400, -65), new Vector2(800, 65), 23, TextAnchor.MiddleCenter);
            selector = new GameObject("Weapon Selection", typeof(RectTransform));
            selector.transform.SetParent(overlay.transform, false); Stretch(selector.GetComponent<RectTransform>());
            for (int i = 0; i < WeaponCatalog.All.Length; i++)
            {
                var definition = WeaponCatalog.All[i];
                var plate = ImageRect(definition.Name + " Choice", selector.transform, new Vector2(.5f, .5f),
                    new Vector2(-560 + i * 226, -135), new Vector2(216, 145), new Color(.08f, .18f, .25f, 1));
                plate.raycastTarget = true;
                var button = plate.gameObject.AddComponent<Button>(); button.targetGraphic = plate;
                var colors = button.colors; colors.highlightedColor = new Color(.35f, .8f, 1);
                colors.pressedColor = new Color(.15f, .55f, .75f); button.colors = colors;
                button.onClick.AddListener(() => game.SelectWeapon(definition.Kind));
                var label = Label("Weapon Details", plate.transform, Vector2.zero, new Vector2(8, 8), new Vector2(200, 129), 21, TextAnchor.MiddleCenter);
                label.text = (i + 1) + "  " + definition.Name + "\n\n" + (definition.IsMelee ? definition.Damage+" DMG / MELEE" :
                    definition.Damage + " DMG / " + definition.Magazine + " ROUNDS") + "\n" + (definition.Automatic ? "AUTO" : definition.IsMelee ? "CLICK TO SLASH" : "SINGLE FIRE");
            }
            if (EventSystem.current == null)
            {
                var events = new GameObject("HUD Event System", typeof(EventSystem), typeof(InputSystemUIInputModule));
                events.transform.SetParent(transform, false);
                events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }
            // 放在结果遮罩之上，让致命命中也能看到确认标记。
            hitMarker.transform.SetAsLastSibling();
            damageText = Label("Hit Damage", parent, new Vector2(.5f, .5f), new Vector2(-200, -90), new Vector2(400, 52), 22, TextAnchor.MiddleCenter);
            abilityHud.transform.SetAsLastSibling();
            passageText.transform.SetAsLastSibling(); // 虚空遮罩之上仍能读到穿越进度。
        }
        void BuildVignette()
        {
            const int size = 128;
            vignetteTexture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "Damage Vignette", wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
            {
                float edge = Mathf.Max(Mathf.Abs(x / (size - 1f) * 2 - 1), Mathf.Abs(y / (size - 1f) * 2 - 1));
                vignetteTexture.SetPixel(x, y, new Color(1, 1, 1, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.45f, 1, edge))));
            }
            vignetteTexture.Apply();
            vignetteSprite = Sprite.Create(vignetteTexture, new Rect(0, 0, size, size), new Vector2(.5f, .5f));
            damageTint.sprite = vignetteSprite;
        }
        void LateUpdate()
        {
            if (game == null || boundHealth == null) return;
            healthText.text = "HP " + Mathf.CeilToInt(boundHealth.Current) + (game.Player.IsCrouching ? "  [C]" : "");
            healthFill.rectTransform.sizeDelta = new Vector2(190 * boundHealth.Current / boundHealth.Maximum, 4);
            armorText.text = "SHIELD " + Mathf.CeilToInt(boundArmor.Current);
            armorText.color = boundArmor.Current > 0 ? Cyan : new Color(1, .5f, .1f);
            armorFill.rectTransform.sizeDelta = new Vector2(190 * boundArmor.Current / Mathf.Max(1, boundArmor.Maximum), 7);
            rechargeText.text = boundHealth.IsDead ? "" : boundArmor.Current >= boundArmor.Maximum ? "ARMOR READY" :
                boundArmor.IsRecharging ? "RECHARGING +" + Mathf.RoundToInt(boundArmor.RechargeRate) + " / SEC" :
                "RECHARGE IN " + boundArmor.DelayRemaining.ToString("0.0") + "s";
            rechargeText.color = boundArmor.IsRecharging ? Cyan : Color.white;
            ammoText.text = boundWeapon.Definition.IsMelee ? (boundWeapon.Model.GetComponent<EquipmentModel>().CompactMelee?"DAGGER":"KNIFE")+" / MELEE" : boundWeapon.IsReloading ? "RELOADING  " + Mathf.RoundToInt(boundWeapon.ReloadProgress * 100) + "%" :
                boundWeapon.Definition.Name + "  " + boundWeapon.Ammo + " / " + (boundWeapon.InfiniteReserve?"∞":boundWeapon.Reserve.ToString());
            ammoText.fontSize = 25;
            ammoText.color = boundWeapon.Ammo == 0 && !boundWeapon.Definition.IsMelee ? new Color(1, .4f, .2f) : Color.white;
            roundText.text = "RIFTWORKS  /  ROUND " + game.RoundNumber;
            bool playing = game.State == GameState.Playing;
            blockedText.enabled=playing && boundWeapon.IsObstructed;
            foreach(var arm in crosshair.GetComponentsInChildren<Image>())arm.color=boundWeapon.IsObstructed?new Color(1,.25f,.12f):Color.white;
            passageText.enabled = playing;
            abilityHud.gameObject.SetActive(game.State == GameState.Playing || game.State == GameState.Paused);
            passageText.text = game.Passage.Hint;
            var rope=game.Player.GetComponent<RopeClimber>();
            if(rope!=null && !string.IsNullOrEmpty(rope.Hint)) passageText.text=rope.Hint;
            var ledge=game.Player.GetComponent<LedgeClimber>();
            if(ledge!=null && !string.IsNullOrEmpty(ledge.Hint))passageText.text=ledge.Hint;
            passageTint.color = new Color(.09f, .025f, .3f, playing ? game.Passage.TransitFlash : 0);
            crosshair.SetActive(playing && !boundWeapon.IsScoped && !game.Passage.IsTransiting);
            var aim=game.Player.AimViewport;
            crosshair.GetComponent<RectTransform>().anchoredPosition=Vector2.Scale(aim-new Vector2(.5f,.5f),canvas.GetComponent<RectTransform>().rect.size);
            hitMarker.rectTransform.anchoredPosition=ReticleOffset-new Vector2(24,24);
            scope.SetActive(playing && boundWeapon.IsMagnified && !game.Passage.IsTransiting);
            oneX.SetActive(playing && boundWeapon.IsOneX && !game.Passage.IsTransiting);
            bool showHit = playing || game.State == GameState.Victory;
            hitMarker.enabled = showHit && Time.unscaledTime < hitUntil;
            damageText.enabled = showHit && Time.unscaledTime < damageUntil;
            damageText.rectTransform.anchoredPosition = new Vector2(-200, game.State == GameState.Victory ? -140 : -90);
            crosshairKick = Mathf.MoveTowards(crosshairKick, 0, Time.unscaledDeltaTime * 28);
            movementSpread = Mathf.MoveTowards(movementSpread, boundWeapon.CurrentSpreadAngle * 6, Time.deltaTime * 25);
            float gap = crosshairKick + movementSpread;
            crosshairArms[1].anchoredPosition = new Vector2(-13 - gap, -1);
            crosshairArms[2].anchoredPosition = new Vector2(5 + gap, -1);
            crosshairArms[3].anchoredPosition = new Vector2(-1, 5 + gap);
            crosshairArms[4].anchoredPosition = new Vector2(-1, -13 - gap);
            damageAlpha = Mathf.MoveTowards(damageAlpha, 0, Time.unscaledDeltaTime * .65f);
            damageTint.color = new Color(damageColor.r, damageColor.g, damageColor.b, damageAlpha);
            overlay.SetActive(!playing && game.State!=GameState.Paused || game.SetupError != null);
            bool selecting = game.State == GameState.Selecting && game.SetupError == null;
            selector.SetActive(selecting);
            titleText.rectTransform.anchoredPosition = new Vector2(-400, selecting ? 90 : 15);
            statusText.rectTransform.anchoredPosition = new Vector2(-400, selecting ? 25 : -65);
            if (game.SetupError != null)
            {
                titleText.text = "SETUP ERROR"; statusText.text = game.SetupError; return;
            }
            if (selecting)
            {
                titleText.text = "CHOOSE YOUR DUEL"; titleText.fontSize = 44; titleText.color = Cyan;
                statusText.text = "Both sides use the same weapon. Click a card or press 1 - 5.";
                statusText.fontSize = 19;
                return;
            }
            titleText.fontSize = 58; statusText.fontSize = 23;
            titleText.text = game.State == GameState.Victory ? "VICTORY" : game.State == GameState.Defeat ? "DEFEAT" : "PAUSED";
            titleText.color = game.State == GameState.Defeat ? new Color(1, .3f, .15f) : Cyan;
            statusText.text = game.State == GameState.Paused ? "Press ESC to resume" : "Press R to choose weapons for the next round";
        }
        void OnDamaged(DamageReport report)
        {
            bool shieldOnly = report.ArmorDamage > 0 && report.HealthDamage == 0;
            damageColor = shieldOnly ? Cyan : new Color(.85f, .06f, .025f);
            damageAlpha = Mathf.Min(.6f, (shieldOnly ? .2f : .3f) + report.Total / 250);
            CombatEffects.Sound(report.ArmorBroken ? FeedbackSound.ArmorBreak : FeedbackSound.Hurt, game.Player.transform.position);
        }
        void OnShot(bool hit) => crosshairKick = boundWeapon.Definition.IsMelee ? 2 : boundWeapon.Definition.Kind == WeaponKind.Sniper ? 8 : 4;
        void OnTargetHit(HitFeedback hit)
        {
            LastDamageShown = hit.Damage; LastHitWasKill = hit.Killed; LastHitBrokeArmor = hit.ArmorBroken;
            LastHitRegion = hit.Region;
            hitUntil = Time.unscaledTime + (hit.Killed ? .35f : .18f);
            damageUntil = Time.unscaledTime + (hit.Killed ? .8f : .65f);
            hitMarker.color = hit.Region == HitRegion.Head ? new Color(1, .8f, .15f) :
                hit.Killed || hit.ArmorBroken ? new Color(1, .5f, .12f) : hit.ArmorDamage > 0 ? Cyan : Color.white;
            hitMarker.fontSize = hit.Killed ? 48 : 40;
            damageText.color = hitMarker.color;
            damageText.text = hit.Killed ? "TARGET ELIMINATED" : hit.ArmorBroken ? "ARMOR BROKEN / " + Mathf.CeilToInt(hit.Damage) + " DAMAGE" :
                hit.ArmorDamage > 0 ? Mathf.CeilToInt(hit.Damage) + " SHIELD / TARGET " + Mathf.CeilToInt(hit.Target.Shield.Current) + " ARMOR" :
                Mathf.CeilToInt(hit.Damage) + " DAMAGE / TARGET " + Mathf.CeilToInt(hit.Target.Current) + " HP";
            if (hit.Region == HitRegion.Head) damageText.text = "HEADSHOT / " + damageText.text;
            else if (hit.Region == HitRegion.Legs) damageText.text = "LEG HIT / " + damageText.text;
        }
        void Unsubscribe()
        {
            if (boundHealth != null) boundHealth.DamageTaken -= OnDamaged;
            if (boundWeapon != null) { boundWeapon.Shot -= OnShot; boundWeapon.TargetHit -= OnTargetHit; }
        }
        void OnDestroy()
        {
            Unsubscribe();
            if (vignetteSprite != null) Destroy(vignetteSprite);
            if (vignetteTexture != null) Destroy(vignetteTexture);
        }
        static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = anchor; rect.pivot = Vector2.zero;
            rect.anchoredPosition = position; rect.sizeDelta = size;
        }
        static void Stretch(RectTransform rect)
        { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero; }
        Text Label(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, int fontSize, TextAnchor alignment)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<Text>(); text.font = font; text.fontSize = fontSize;
            text.alignment = alignment; text.color = Color.white; text.raycastTarget = false;
            Place(text.rectTransform, anchor, position, size);
            return text;
        }
        static Image ImageRect(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>(); image.color = color; image.raycastTarget = false;
            Place(image.rectTransform, anchor, position, size);
            return image;
        }
    }
}

