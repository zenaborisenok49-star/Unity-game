using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class GameManager : MonoBehaviour
{
    private double score = 0;
    private long clicks = 0;
    private double pwr = 1;
    private double cps = 0;
    private double pCost = 15;
    private double aCost = 50;
    private int prestigeCores = 0;
    private double prestigeMult = 1.0;

    private bool sndOn = true;
    private int fpsLimit = 0;

    private float combo = 1.0f;
    private float comboTimer = 0f;
    private float lastClickTime = -10f;

    private bool goldenActive = false;
    private float goldenTimer = 0f;
    private float nextGoldenTimer = 45f;
    private int buffMult = 1;
    private float buffTimer = 0f;
    private float autoTimer = 0f;
    private float saveTimer = 0f;

    private Text txtFps, txtScore, txtCombo, txtBuff, txtCoreSub, txtPwrCost, txtAutCost, txtStats, txtPrestige, txtMult, txtSnd;
    private Text txtSettingsCores, txtSettingsMult;
    private Image imgCoreRing, imgPwrBtn, imgAutBtn, imgPrestigeBtn;
    private RectTransform coreRect, goldenRect;
    private GameObject settingsPanel, goldenObj;
    private float corePulse = 0f;

    private AudioSource audioSrc;
    private AudioClip clipClick, clipBuy, clipPrestige;

    private readonly Color colBg = new Color32(12, 14, 20, 255);
    private readonly Color colCard = new Color32(24, 28, 40, 255);
    private readonly Color colCyan = new Color32(0, 255, 255, 255);
    private readonly Color colGold = new Color32(255, 200, 50, 255);
    private readonly Color colPurple = new Color32(180, 50, 255, 255);
    private readonly Color colPink = new Color32(255, 0, 128, 255);
    private readonly Color colBuy = new Color32(40, 200, 120, 255);
    private readonly Color colDisabled = new Color32(50, 55, 70, 255);

    private float fpsUpdateTimer = 0f;
    private int frameCount = 0;

    void Start()
    {
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = -1;

        LoadGame();
        SetupAudio();
        BuildUI();
        ApplyFpsLimit(fpsLimit);
    }

    void SetupAudio()
    {
        audioSrc = gameObject.AddComponent<AudioSource>();
        clipClick = CreateTone(880f, 0.05f, 40f, 0.3f);
        clipBuy = CreateTone(550f, 0.15f, 15f, 0.4f);
        clipPrestige = CreateSweep(440f, 1320f, 0.6f, 4f, 0.4f);
    }

    AudioClip CreateTone(float freq, float duration, float decay, float vol)
    {
        int sampleRate = 44100;
        int samples = Mathf.CeilToInt(sampleRate * duration);
        float[] data = new float[samples];
        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / sampleRate;
            data[i] = Mathf.Sin(2 * Mathf.PI * freq * t) * Mathf.Exp(-t * decay) * vol;
        }
        AudioClip clip = AudioClip.Create("tone", samples, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    AudioClip CreateSweep(float fStart, float fEnd, float duration, float decay, float vol)
    {
        int sampleRate = 44100;
        int samples = Mathf.CeilToInt(sampleRate * duration);
        float[] data = new float[samples];
        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / sampleRate;
            float f = Mathf.Lerp(fStart, fEnd, t / duration);
            data[i] = Mathf.Sin(2 * Mathf.PI * f * t) * Mathf.Exp(-t * decay) * vol;
        }
        AudioClip clip = AudioClip.Create("sweep", samples, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    void BuildUI()
    {
        var camObj = new GameObject("MainCamera");
        var cam = camObj.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = colBg;
        cam.orthographic = true;

        var esObj = new GameObject("EventSystem");
        esObj.AddComponent<EventSystem>();
        esObj.AddComponent<StandaloneInputModule>();

        var canvasObj = new GameObject("Canvas");
        var canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObj.AddComponent<GraphicRaycaster>();

        Transform root = canvasObj.transform;

        var fpsBtn = CreateButton(root, new Vector2(-580, 330), new Vector2(90, 34), colCard, "0", 18, Color.gray, null);
        txtFps = fpsBtn.GetComponentInChildren<Text>();

        var sndBtn = CreateButton(root, new Vector2(-460, 330), new Vector2(130, 34), colCard, "SOUND: ON", 16, colCyan, () => {
            sndOn = !sndOn;
            txtSnd.text = sndOn ? "SOUND: ON" : "SOUND: OFF";
            txtSnd.color = sndOn ? colCyan : Color.gray;
        });
        txtSnd = sndBtn.GetComponentInChildren<Text>();

        CreateButton(root, new Vector2(490, 330), new Vector2(160, 34), colCard, "FULLSCREEN", 16, Color.white, () => {
            Screen.fullScreen = !Screen.fullScreen;
        });

        CreateButton(root, new Vector2(600, 330), new Vector2(36, 34), colCard, "SET", 14, Color.white, () => {
            settingsPanel.SetActive(true);
            UpdateSettingsText();
        });

        txtScore = CreateText(root, new Vector2(0, 275), new Vector2(800, 80), "0", 62, Color.white, FontStyle.Bold);
        txtCombo = CreateText(root, new Vector2(0, 215), new Vector2(400, 40), "", 26, colCyan, FontStyle.Bold);
        txtBuff = CreateText(root, new Vector2(0, 175), new Vector2(400, 40), "", 24, colGold, FontStyle.Bold);

        var coreBtn = CreateButton(root, new Vector2(0, 25), new Vector2(220, 220), colCyan, "", 10, Color.white, OnCoreClick);
        coreRect = coreBtn.GetComponent<RectTransform>();
        imgCoreRing = coreBtn.GetComponent<Image>();

        var coreInner = CreatePanel(coreBtn.transform, Vector2.zero, new Vector2(206, 206), colCard);
        CreateText(coreInner.transform, new Vector2(0, 12), new Vector2(150, 120), "F", 96, colCyan, FontStyle.Bold);
        txtCoreSub = CreateText(coreInner.transform, new Vector2(0, -65), new Vector2(180, 35), "+ 1", 22, Color.gray, FontStyle.Normal);

        var presBtn = CreateButton(root, new Vector2(0, -125), new Vector2(330, 46), colCard, "NEXT PRESTIGE IN 10 000", 17, Color.gray, DoPrestige);
        imgPrestigeBtn = presBtn.GetComponent<Image>();
        txtPrestige = presBtn.GetComponentInChildren<Text>();
        txtMult = CreateText(root, new Vector2(0, -162), new Vector2(250, 30), "MULT: x1.0", 17, colCyan, FontStyle.Bold);

        var panel = CreatePanel(root, new Vector2(0, -265), new Vector2(540, 145), colCard);
        txtStats = CreateText(panel.transform, new Vector2(0, 45), new Vector2(490, 30), "Clicks: 0          Auto: 0/sec", 17, Color.gray, FontStyle.Normal);

        var pwrBtn = CreateButton(panel.transform, new Vector2(-125, -20), new Vector2(235, 62), colDisabled, "UPGRADE CLICK\nCost: 15", 17, Color.white, BuyPower);
        imgPwrBtn = pwrBtn.GetComponent<Image>();
        txtPwrCost = pwrBtn.GetComponentInChildren<Text>();

        var autBtn = CreateButton(panel.transform, new Vector2(125, -20), new Vector2(235, 62), colDisabled, "AUTO-CLICKER\nCost: 50", 17, Color.white, BuyAuto);
        imgAutBtn = autBtn.GetComponent<Image>();
        txtAutCost = autBtn.GetComponentInChildren<Text>();

        var gBtn = CreateButton(root, new Vector2(350, 0), new Vector2(55, 55), colGold, "x7", 20, colBg, OnGoldenClick);
        goldenObj = gBtn.gameObject;
        goldenRect = gBtn.GetComponent<RectTransform>();
        goldenObj.SetActive(false);

        BuildSettingsPanel(root);
    }

    void BuildSettingsPanel(Transform root)
    {
        settingsPanel = CreatePanel(root, Vector2.zero, new Vector2(1280, 720), new Color32(5, 5, 8, 230));
        var box = CreatePanel(settingsPanel.transform, Vector2.zero, new Vector2(760, 480), colCard);

        CreateText(box.transform, new Vector2(0, 190), new Vector2(400, 50), "SETTINGS", 40, Color.white, FontStyle.Bold);
        CreateText(box.transform, new Vector2(0, 125), new Vector2(400, 30), "FPS LIMIT", 20, Color.gray, FontStyle.Normal);

        CreateButton(box.transform, new Vector2(-195, 80), new Vector2(110, 42), colCard, "30", 18, Color.white, () => ApplyFpsLimit(30));
        CreateButton(box.transform, new Vector2(-65, 80), new Vector2(110, 42), colCard, "60", 18, Color.white, () => ApplyFpsLimit(60));
        CreateButton(box.transform, new Vector2(65, 80), new Vector2(110, 42), colCard, "120", 18, Color.white, () => ApplyFpsLimit(120));
        CreateButton(box.transform, new Vector2(195, 80), new Vector2(110, 42), colCard, "MAX", 18, Color.white, () => ApplyFpsLimit(0));

        txtSettingsCores = CreateText(box.transform, new Vector2(0, -10), new Vector2(500, 35), "PRESTIGE CORES: 0", 20, colPurple, FontStyle.Bold);
        txtSettingsMult = CreateText(box.transform, new Vector2(0, -45), new Vector2(500, 35), "INCOME MULTIPLIER: x1.0", 20, colPurple, FontStyle.Bold);

        CreateButton(box.transform, new Vector2(-110, -140), new Vector2(190, 46), new Color32(180, 50, 50, 255), "RESET DATA", 18, Color.white, () => {
            ResetProgress();
            settingsPanel.SetActive(false);
        });

        CreateButton(box.transform, new Vector2(110, -140), new Vector2(160, 46), colPink, "BACK", 18, Color.white, () => {
            settingsPanel.SetActive(false);
        });

        settingsPanel.SetActive(false);
    }

    void ApplyFpsLimit(int limit)
    {
        fpsLimit = limit;
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = (limit == 0) ? -1 : limit;
    }

    void OnCoreClick()
    {
        if (Time.time - lastClickTime < 0.6f)
            combo = Mathf.Min(combo + 0.05f, 5.0f);
        else
            combo = 1.0f;

        comboTimer = 1.2f;
        lastClickTime = Time.time;
        corePulse = 1.0f;

        double dmg = Math.Floor(pwr * combo * buffMult * prestigeMult);
        score += dmg;
        clicks++;

        if (sndOn && clipClick != null)
        {
            audioSrc.pitch = Mathf.Min(2.0f, 0.8f + combo * 0.2f);
            audioSrc.PlayOneShot(clipClick);
        }
    }

    void BuyPower()
    {
        if (score >= pCost)
        {
            score -= pCost;
            pwr += 1;
            pCost = Math.Floor(pCost * 1.35);
            if (sndOn && clipBuy != null) { audioSrc.pitch = 1f; audioSrc.PlayOneShot(clipBuy); }
        }
    }

    void BuyAuto()
    {
        if (score >= aCost)
        {
            score -= aCost;
            cps += 1;
            aCost = Math.Floor(aCost * 1.4);
            if (sndOn && clipBuy != null) { audioSrc.pitch = 1f; audioSrc.PlayOneShot(clipBuy); }
        }
    }

    double GetPrestigeCost()
    {
        return 10000.0 * Math.Pow(prestigeCores + 1, 2);
    }

    void DoPrestige()
    {
        double cost = GetPrestigeCost();
        if (score >= cost)
        {
            prestigeCores++;
            prestigeMult = 1.0 + prestigeCores;
            score = 0; clicks = 0; pwr = 1; cps = 0;
            pCost = 15; aCost = 50;
            combo = 1.0f; comboTimer = 0f;
            buffMult = 1; buffTimer = 0f;
            goldenActive = false;
            goldenObj.SetActive(false);
            if (sndOn && clipPrestige != null) { audioSrc.pitch = 1f; audioSrc.PlayOneShot(clipPrestige); }
            SaveGame();
        }
    }

    void OnGoldenClick()
    {
        goldenActive = false;
        goldenObj.SetActive(false);
        buffMult = 7;
        buffTimer = 10f;
        if (sndOn && clipBuy != null) { audioSrc.pitch = 1.2f; audioSrc.PlayOneShot(clipBuy); }
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;

        frameCount++;
        fpsUpdateTimer += dt;
        if (fpsUpdateTimer >= 0.25f)
        {
            txtFps.text = Mathf.RoundToInt(frameCount / fpsUpdateTimer).ToString();
            frameCount = 0;
            fpsUpdateTimer = 0f;
        }

        if (comboTimer > 0f)
        {
            comboTimer -= dt;
            if (comboTimer <= 0f) combo = 1.0f;
        }

        if (buffTimer > 0f)
        {
            buffTimer -= dt;
            if (buffTimer <= 0f) buffMult = 1;
        }

        if (cps > 0)
        {
            autoTimer += dt;
            if (autoTimer >= 1.0f)
            {
                score += Math.Floor(cps * prestigeMult);
                autoTimer -= 1.0f;
            }
        }

        if (!goldenActive)
        {
            nextGoldenTimer -= dt;
            if (nextGoldenTimer <= 0f)
            {
                goldenActive = true;
                goldenTimer = 6f;
                float side = UnityEngine.Random.value > 0.5f ? 1f : -1f;
                goldenRect.anchoredPosition = new Vector2(side * UnityEngine.Random.Range(260f, 540f), UnityEngine.Random.Range(-150f, 180f));
                goldenObj.SetActive(true);
            }
        }
        else
        {
            goldenTimer -= dt;
            if (goldenTimer <= 0f)
            {
                goldenActive = false;
                goldenObj.SetActive(false);
                nextGoldenTimer = UnityEngine.Random.Range(40f, 80f);
            }
        }

        if (corePulse > 0f)
        {
            corePulse = Mathf.Max(0f, corePulse - dt * 6f);
            float s = 1f + corePulse * 0.06f;
            coreRect.localScale = new Vector3(s, s, 1f);
        }

        saveTimer += dt;
        if (saveTimer >= 10f)
        {
            SaveGame();
            saveTimer = 0f;
        }

        UpdateUI();
    }

    void UpdateUI()
    {
        txtScore.text = Fmt(score);
        txtCombo.text = combo > 1.01f ? $"COMBO x{combo:F2}" : "";
        txtCombo.color = combo > 3.0f ? colPink : colCyan;
        txtBuff.text = buffTimer > 0f ? $"BONUS x{buffMult} ({Mathf.CeilToInt(buffTimer)}s)" : "";

        Color activeCol = buffTimer > 0f ? colGold : (prestigeCores > 0 ? colPurple : colCyan);
        imgCoreRing.color = activeCol;
        txtCoreSub.text = "+ " + Fmt(Math.Floor(pwr * combo * buffMult * prestigeMult));

        imgPwrBtn.color = score >= pCost ? colBuy : colDisabled;
        txtPwrCost.text = $"UPGRADE CLICK\nCost: {Fmt(pCost)}";

        imgAutBtn.color = score >= aCost ? colBuy : colDisabled;
        txtAutCost.text = $"AUTO-CLICKER\nCost: {Fmt(aCost)}";

        txtStats.text = $"Clicks: {Fmt(clicks)}          Auto: {Fmt(cps)}/sec";

        double pReq = GetPrestigeCost();
        if (score >= pReq)
        {
            imgPrestigeBtn.color = colPurple;
            txtPrestige.color = Color.white;
            txtPrestige.text = $"PRESTIGE (+1 CORE) x{prestigeMult:F0}";
        }
        else
        {
            imgPrestigeBtn.color = colCard;
            txtPrestige.color = Color.gray;
            txtPrestige.text = $"NEXT PRESTIGE IN {Fmt(pReq - score)}";
        }
        txtMult.text = $"MULT: x{prestigeMult:F1}";
    }

    void UpdateSettingsText()
    {
        txtSettingsCores.text = $"PRESTIGE CORES: {prestigeCores}";
        txtSettingsMult.text = $"INCOME MULTIPLIER: x{prestigeMult:F1}";
    }

    string Fmt(double n)
    {
        return Math.Floor(n).ToString("N0").Replace(",", " ");
    }

    void SaveGame()
    {
        PlayerPrefs.SetString("score", score.ToString());
        PlayerPrefs.SetString("clicks", clicks.ToString());
        PlayerPrefs.SetString("pwr", pwr.ToString());
        PlayerPrefs.SetString("cps", cps.ToString());
        PlayerPrefs.SetString("pCost", pCost.ToString());
        PlayerPrefs.SetString("aCost", aCost.ToString());
        PlayerPrefs.SetInt("prestigeCores", prestigeCores);
        PlayerPrefs.Save();
    }

    void LoadGame()
    {
        if (PlayerPrefs.HasKey("score"))
        {
            double.TryParse(PlayerPrefs.GetString("score"), out score);
            long.TryParse(PlayerPrefs.GetString("clicks"), out clicks);
            double.TryParse(PlayerPrefs.GetString("pwr"), out pwr);
            double.TryParse(PlayerPrefs.GetString("cps"), out cps);
            double.TryParse(PlayerPrefs.GetString("pCost"), out pCost);
            double.TryParse(PlayerPrefs.GetString("aCost"), out aCost);
            prestigeCores = PlayerPrefs.GetInt("prestigeCores", 0);
            prestigeMult = 1.0 + prestigeCores;
        }
    }

    void ResetProgress()
    {
        score = 0; clicks = 0; pwr = 1; cps = 0;
        pCost = 15; aCost = 50;
        prestigeCores = 0; prestigeMult = 1.0;
        SaveGame();
    }

    void OnApplicationQuit()
    {
        SaveGame();
    }

    GameObject CreatePanel(Transform parent, Vector2 pos, Vector2 size, Color col)
    {
        var go = new GameObject("Panel");
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        var img = go.AddComponent<Image>();
        img.color = col;
        return go;
    }

    Text CreateText(Transform parent, Vector2 pos, Vector2 size, string content, int fontSize, Color col, FontStyle style)
    {
        var go = new GameObject("Text");
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        var txt = go.AddComponent<Text>();
        txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        txt.text = content;
        txt.fontSize = fontSize;
        txt.color = col;
        txt.fontStyle = style;
        txt.alignment = TextAnchor.MiddleCenter;
        return txt;
    }

    Button CreateButton(Transform parent, Vector2 pos, Vector2 size, Color bgCol, string label, int fontSize, Color txtCol, UnityEngine.Events.UnityAction onClick)
    {
        var go = CreatePanel(parent, pos, size, bgCol);
        var btn = go.AddComponent<Button>();
        if (onClick != null) btn.onClick.AddListener(onClick);
        if (!string.IsNullOrEmpty(label))
            CreateText(go.transform, Vector2.zero, size, label, fontSize, txtCol, FontStyle.Bold);
        return btn;
    }
}
