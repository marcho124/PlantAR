using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Xml;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using Vuforia;
using Image = UnityEngine.UI.Image;

// Membangun 3 scene utama (Menu, AR dengan Vuforia Engine, Credits) dan UI responsif portrait.
public static class PlantARSceneBuilder
{
    private const string ScenesFolder = "Assets/Scenes";
    private const string MenuScenePath = ScenesFolder + "/Menu.unity";
    private const string ARScenePath = ScenesFolder + "/AR.unity";
    private const string CreditsScenePath = ScenesFolder + "/Credits.unity";
    private const string AudioManagerPrefabPath = "Assets/Prefabs/AudioManager.prefab";
    private const string CreditsMarkdownPath = "Assets/Credits/CREDITS.md";
    private const string VuforiaDataSetPath = "Vuforia/ARProject.xml";

    // Palet warna hijau / krem sesuai desain tugas
    private static readonly Color CreamBg = new Color(0.957f, 0.969f, 0.933f, 1f);       // #F4F7EE
    private static readonly Color PanelCream = new Color(0.965f, 0.973f, 0.941f, 0.94f);
    private static readonly Color DarkGreen = new Color(0.118f, 0.314f, 0.196f, 1f);     // #1E5032
    private static readonly Color PrimaryGreen = new Color(0.180f, 0.490f, 0.278f, 1f);  // #2E7D47
    private static readonly Color SecondaryGreen = new Color(0.286f, 0.569f, 0.365f, 1f);
    private static readonly Color DarkText = new Color(0.11f, 0.17f, 0.13f, 1f);
    private static readonly Color MutedText = new Color(0.27f, 0.36f, 0.29f, 1f);

    [MenuItem("Tools/Plant AR/Build Scenes", false, 4)]
    public static void BuildAllScenes()
    {
        if (!AssetDatabase.IsValidFolder(ScenesFolder))
            AssetDatabase.CreateFolder("Assets", "Scenes");

        BuildMenuScene();
        BuildARScene();
        BuildCreditsScene();

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(MenuScenePath, true),
            new EditorBuildSettingsScene(ARScenePath, true),
            new EditorBuildSettingsScene(CreditsScenePath, true),
        };

        // Buka kembali scene Menu agar siap diinspeksi.
        EditorSceneManager.OpenScene(MenuScenePath, OpenSceneMode.Single);
        AssetDatabase.SaveAssets();

        const string msg = "3 scene (Menu, AR Vuforia, Credits) berhasil dibuat dan didaftarkan ke Build Settings.";
        Debug.Log("[Plant AR] " + msg);
    }

    private static void BuildMenuScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        camGo.tag = "MainCamera";
        var cam = camGo.GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = CreamBg;

        CreateEventSystem();
        EnsureAudioManagerInScene();
        var sceneFlow = new GameObject("SceneFlow").AddComponent<SceneFlow>();

        var canvas = CreatePortraitCanvas("MenuCanvas");
        var bg = CreatePanel("Background", canvas.transform, CreamBg);
        StretchFull(bg.GetComponent<RectTransform>());

        // Header
        var title = CreateText("Title", bg.transform, "PLANT AR\nEDUKASI SDGs", 64, FontStyles.Bold, DarkGreen, TextAlignmentOptions.Center);
        SetAnchors(title.rectTransform, new Vector2(0.08f, 0.68f), new Vector2(0.92f, 0.88f));

        var subtitle = CreateText("Subtitle", bg.transform, "Jelajahi 4 Tahap Pertumbuhan Tanaman\nBerbasis Sustainable Development Goals", 34, FontStyles.Normal, MutedText, TextAlignmentOptions.Center);
        SetAnchors(subtitle.rectTransform, new Vector2(0.08f, 0.56f), new Vector2(0.92f, 0.67f));

        // Tombol utama (>= 120 px tinggi)
        var stack = new GameObject("ButtonGroup", typeof(RectTransform), typeof(VerticalLayoutGroup));
        stack.transform.SetParent(bg.transform, false);
        var stackRect = stack.GetComponent<RectTransform>();
        SetAnchors(stackRect, new Vector2(0.12f, 0.16f), new Vector2(0.88f, 0.50f));
        var vlg = stack.GetComponent<VerticalLayoutGroup>();
        vlg.spacing = 28f;
        vlg.childControlWidth = true;
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;
        vlg.childAlignment = TextAnchor.MiddleCenter;

        var startBtn = CreateButton("BtnMulai", stack.transform, "Mulai AR", PrimaryGreen, Color.white, 140f);
        UnityEventTools.AddPersistentListener(startBtn.onClick, sceneFlow.GoToAR);

        var creditsBtn = CreateButton("BtnCredits", stack.transform, "Credits", SecondaryGreen, Color.white, 130f);
        UnityEventTools.AddPersistentListener(creditsBtn.onClick, sceneFlow.GoToCredits);

        var quitBtn = CreateButton("BtnKeluar", stack.transform, "Keluar", new Color(0.45f, 0.25f, 0.22f, 1f), Color.white, 125f);
        var confirmPopup = CreateConfirmDialogModal(
            canvas.transform,
            "Keluar Aplikasi?",
            "Apakah Anda yakin ingin keluar dari aplikasi Plant AR?",
            "Ya, Keluar",
            "Batal",
            sceneFlow.QuitApp);
        UnityEventTools.AddPersistentListener(quitBtn.onClick, confirmPopup.OpenDefault);

        EditorSceneManager.SaveScene(scene, MenuScenePath);
    }

    private static void BuildARScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Directional Light standar Built-in
        var lightGo = new GameObject("Directional Light", typeof(Light));
        var light = lightGo.GetComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.1f;
        lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        // Vuforia ARCamera
        CreateVuforiaARCamera();

        // 10 Vuforia ImageTarget untuk seluruh PlantData sesuai ARProject.xml
        var xmlTargets = LoadVuforiaXmlTargets();
        var allPlants = LoadAllPlantData();
        for (int i = 0; i < allPlants.Count; i++)
        {
            CreateVuforiaImageTarget(allPlants[i], i, xmlTargets);
        }

        // EventSystem, Audio & Navigasi
        CreateEventSystem();
        EnsureAudioManagerInScene();
        var sceneFlow = new GameObject("SceneFlow").AddComponent<SceneFlow>();

        // Canvas UI AR (Portrait)
        var canvas = CreatePortraitCanvas("ARCanvas");
        var uiBridge = canvas.gameObject.AddComponent<PlantUIBridge>();
        var infoPanel = canvas.gameObject.AddComponent<PlantInfoPanel>();

        // Tombol Kembali ke Menu (pojok kiri atas, tinggi ~144 px >= 120 px)
        var backBtn = CreateButton("BtnKembali", canvas.transform, "Kembali ke Menu", DarkGreen, Color.white, 130f);
        SetAnchors(backBtn.GetComponent<RectTransform>(), new Vector2(0.04f, 0.90f), new Vector2(0.46f, 0.975f));
        var backLabel = backBtn.GetComponentInChildren<TMP_Text>(true);
        backLabel.enableAutoSizing = true;
        backLabel.fontSizeMin = 20f;
        backLabel.fontSizeMax = 34f;

        // Tombol Sembunyikan/Tampilkan UI (pojok kanan atas, tinggi ~144 px >= 120 px)
        var toggleUiBtn = CreateButton("BtnToggleUI", canvas.transform, "Sembunyikan UI", SecondaryGreen, Color.white, 130f);
        SetAnchors(toggleUiBtn.GetComponent<RectTransform>(), new Vector2(0.54f, 0.90f), new Vector2(0.96f, 0.975f));
        var toggleUiLabel = toggleUiBtn.GetComponentInChildren<TMP_Text>(true);
        toggleUiLabel.enableAutoSizing = true;
        toggleUiLabel.fontSizeMin = 20f;
        toggleUiLabel.fontSizeMax = 34f;
        UnityEventTools.AddPersistentListener(toggleUiBtn.onClick, infoPanel.ToggleUiVisibility);

        // Petunjuk saat belum ada marker terdeteksi
        var scanHint = CreatePanel("ScanHint", canvas.transform, new Color(0.118f, 0.314f, 0.196f, 0.85f));
        SetAnchors(scanHint.GetComponent<RectTransform>(), new Vector2(0.08f, 0.45f), new Vector2(0.92f, 0.57f));
        var hintText = CreateText("HintText", scanHint.transform, "Arahkan kamera ke kartu tanaman", 36, FontStyles.Bold, Color.white, TextAlignmentOptions.Center, true);
        StretchFull(hintText.rectTransform, 20f);

        // Panel Info Edukasi (bagian bawah layar portrait, tinggi ~806 px pada 1080x1920)
        var panelRoot = CreatePanel("InfoPanel", canvas.transform, PanelCream);
        SetAnchors(panelRoot.GetComponent<RectTransform>(), new Vector2(0.03f, 0.02f), new Vector2(0.97f, 0.44f));

        var namaLokal = CreateText("NamaLokal", panelRoot.transform, "Nama Tanaman", 38, FontStyles.Bold, DarkGreen, TextAlignmentOptions.Left, true);
        SetAnchors(namaLokal.rectTransform, new Vector2(0.04f, 0.85f), new Vector2(0.56f, 0.96f));

        var namaIlmiah = CreateText("NamaIlmiah", panelRoot.transform, "Nama Ilmiah", 24, FontStyles.Italic, MutedText, TextAlignmentOptions.Left, true);
        SetAnchors(namaIlmiah.rectTransform, new Vector2(0.04f, 0.76f), new Vector2(0.96f, 0.84f));

        var tahapText = CreateText("TahapText", panelRoot.transform, "Tahap 1/4: Bibit", 28, FontStyles.Bold, PrimaryGreen, TextAlignmentOptions.Right, true);
        SetAnchors(tahapText.rectTransform, new Vector2(0.56f, 0.85f), new Vector2(0.96f, 0.96f));

        // Container lencana SDGs
        var sdgContainer = new GameObject("SdgBadgeContainer", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        sdgContainer.transform.SetParent(panelRoot.transform, false);
        SetAnchors(sdgContainer.GetComponent<RectTransform>(), new Vector2(0.04f, 0.66f), new Vector2(0.96f, 0.75f));
        var hlg = sdgContainer.GetComponent<HorizontalLayoutGroup>();
        hlg.spacing = 12f;
        hlg.childControlWidth = false;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = true;

        var badgeTemplate = CreatePanel("SdgBadgeTemplate", sdgContainer.transform, PrimaryGreen);
        var badgeRect = badgeTemplate.GetComponent<RectTransform>();
        badgeRect.sizeDelta = new Vector2(150f, 52f);
        var badgeLabel = CreateText("Label", badgeTemplate.transform, "SDG 2", 24, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
        StretchFull(badgeLabel.rectTransform, 6f);
        badgeTemplate.SetActive(false);

        // Area ScrollRect agar teks lengkap tiap tahap terbaca rapi tanpa terpotong
        var scrollGo = new GameObject("InfoScrollView", typeof(RectTransform), typeof(Image), typeof(ScrollRect), typeof(RectMask2D));
        scrollGo.transform.SetParent(panelRoot.transform, false);
        SetAnchors(scrollGo.GetComponent<RectTransform>(), new Vector2(0.04f, 0.20f), new Vector2(0.96f, 0.64f));
        var scrollBg = scrollGo.GetComponent<Image>();
        scrollBg.color = new Color(1f, 1f, 1f, 0.01f);

        var contentGo = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        contentGo.transform.SetParent(scrollGo.transform, false);
        var contentRect = contentGo.GetComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0f, 1f);
        contentRect.anchorMax = new Vector2(1f, 1f);
        contentRect.pivot = new Vector2(0.5f, 1f);
        contentRect.offsetMin = Vector2.zero;
        contentRect.offsetMax = Vector2.zero;

        var contentVlg = contentGo.GetComponent<VerticalLayoutGroup>();
        contentVlg.spacing = 12f;
        contentVlg.padding = new RectOffset(2, 6, 2, 8);
        contentVlg.childControlWidth = true;
        contentVlg.childControlHeight = true;
        contentVlg.childForceExpandWidth = true;
        contentVlg.childForceExpandHeight = false;

        var fitter = contentGo.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var scrollRect = scrollGo.GetComponent<ScrollRect>();
        scrollRect.viewport = scrollGo.GetComponent<RectTransform>();
        scrollRect.content = contentRect;
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.movementType = ScrollRect.MovementType.Clamped;
        scrollRect.scrollSensitivity = 30f;

        // Konten edukasi per tahap
        var ringkasan = CreateText("Ringkasan", contentGo.transform, "Ringkasan tanaman...", 24, FontStyles.Normal, DarkText, TextAlignmentOptions.TopLeft, false);
        var kebutuhan = CreateText("KebutuhanTumbuh", contentGo.transform, "Kebutuhan tumbuh...", 23, FontStyles.Normal, MutedText, TextAlignmentOptions.TopLeft, false);
        var faktaSdg = CreateText("FaktaSDGs", contentGo.transform, "Fakta SDGs...", 23, FontStyles.Normal, DarkGreen, TextAlignmentOptions.TopLeft, false);

        // Tombol Tahap Sebelumnya & Berikutnya (tinggi ~137 px >= 120 px)
        var prevBtn = CreateButton("BtnPrevStage", panelRoot.transform, "Tahap Sebelumnya", SecondaryGreen, Color.white, 130f);
        SetAnchors(prevBtn.GetComponent<RectTransform>(), new Vector2(0.04f, 0.02f), new Vector2(0.48f, 0.18f));
        UnityEventTools.AddPersistentListener(prevBtn.onClick, uiBridge.Previous);

        var nextBtn = CreateButton("BtnNextStage", panelRoot.transform, "Tahap Berikutnya", PrimaryGreen, Color.white, 130f);
        SetAnchors(nextBtn.GetComponent<RectTransform>(), new Vector2(0.52f, 0.02f), new Vector2(0.96f, 0.18f));
        UnityEventTools.AddPersistentListener(nextBtn.onClick, uiBridge.Next);

        // Hubungkan SerializedObject PlantUIBridge & PlantInfoPanel
        var bridgeSo = new SerializedObject(uiBridge);
        bridgeSo.FindProperty("infoPanel").objectReferenceValue = infoPanel;
        bridgeSo.ApplyModifiedPropertiesWithoutUndo();

        // Modal Kuis Pilihan Ganda per Tahap
        var quizPanel = CreateStageQuizModal(canvas.transform);

        // Modal Konfirmasi Kembali ke Menu
        var confirmPopup = CreateConfirmDialogModal(
            canvas.transform,
            "Kembali ke Menu?",
            "Progres kuis pada sesi AR saat ini akan direset jika kembali ke menu utama.\n\nYakin ingin kembali ke menu?",
            "Ya, ke Menu",
            "Batal",
            sceneFlow.GoToMenu);
        UnityEventTools.AddPersistentListener(backBtn.onClick, confirmPopup.OpenDefault);

        var so = new SerializedObject(infoPanel);
        so.FindProperty("panelRoot").objectReferenceValue = panelRoot;
        so.FindProperty("scanHintRoot").objectReferenceValue = scanHint;
        so.FindProperty("backButtonRoot").objectReferenceValue = backBtn.gameObject;
        so.FindProperty("toggleUiButtonImage").objectReferenceValue = toggleUiBtn.GetComponent<Image>();
        so.FindProperty("toggleUiButtonLabel").objectReferenceValue = toggleUiLabel;
        so.FindProperty("namaLokalText").objectReferenceValue = namaLokal;
        so.FindProperty("namaIlmiahText").objectReferenceValue = namaIlmiah;
        so.FindProperty("tahapText").objectReferenceValue = tahapText;
        so.FindProperty("ringkasanText").objectReferenceValue = ringkasan;
        so.FindProperty("kebutuhanTumbuhText").objectReferenceValue = kebutuhan;
        so.FindProperty("faktaSDGsText").objectReferenceValue = faktaSdg;
        so.FindProperty("infoScrollRect").objectReferenceValue = scrollRect;
        so.FindProperty("sdgBadgeContainer").objectReferenceValue = sdgContainer.transform;
        so.FindProperty("sdgBadgePrefab").objectReferenceValue = badgeTemplate;
        so.FindProperty("quizPanel").objectReferenceValue = quizPanel;
        so.FindProperty("prevStageButton").objectReferenceValue = prevBtn;
        so.FindProperty("nextStageButton").objectReferenceValue = nextBtn;
        so.FindProperty("nextStageButtonLabel").objectReferenceValue = nextBtn.GetComponentInChildren<TMP_Text>(true);
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.SaveScene(scene, ARScenePath);
    }

    private static StageQuizPanel CreateStageQuizModal(Transform canvasTransform)
    {
        var quizController = canvasTransform.gameObject.AddComponent<StageQuizPanel>();

        var overlay = CreatePanel("QuizModalOverlay", canvasTransform, new Color(0.05f, 0.09f, 0.06f, 0.78f));
        StretchFull(overlay.GetComponent<RectTransform>());

        var card = CreatePanel("QuizCard", overlay.transform, CreamBg);
        SetAnchors(card.GetComponent<RectTransform>(), new Vector2(0.05f, 0.12f), new Vector2(0.95f, 0.88f));

        // Header: Badge Level Kesulitan + Tombol Kembali
        var diffBadge = CreatePanel("DifficultyBadge", card.transform, PrimaryGreen);
        SetAnchors(diffBadge.GetComponent<RectTransform>(), new Vector2(0.05f, 0.89f), new Vector2(0.60f, 0.96f));
        var diffText = CreateText("DifficultyText", diffBadge.transform, "Level 1 • Mudah", 26, FontStyles.Bold, Color.white, TextAlignmentOptions.Center, true);
        StretchFull(diffText.rectTransform, 10f);

        var closeBtn = CreateButton("BtnTutupKuis", card.transform, "Kembali", new Color(0.45f, 0.50f, 0.44f, 1f), Color.white, 120f);
        SetAnchors(closeBtn.GetComponent<RectTransform>(), new Vector2(0.65f, 0.885f), new Vector2(0.95f, 0.965f));

        var contextTitle = CreateText("QuizContextTitle", card.transform, "Tanaman • Tahap 1", 26, FontStyles.Bold, DarkGreen, TextAlignmentOptions.Left, true);
        SetAnchors(contextTitle.rectTransform, new Vector2(0.05f, 0.81f), new Vector2(0.95f, 0.875f));

        var questionText = CreateText("QuestionText", card.transform, "Pertanyaan kuis...", 30, FontStyles.Bold, DarkText, TextAlignmentOptions.TopLeft, true);
        SetAnchors(questionText.rectTransform, new Vector2(0.05f, 0.66f), new Vector2(0.95f, 0.80f));

        // 4 Pilihan Jawaban (tinggi masing-masing ~137 px >= 120 px pada 1080x1920)
        var optionsGroup = new GameObject("OptionsGroup", typeof(RectTransform), typeof(VerticalLayoutGroup));
        optionsGroup.transform.SetParent(card.transform, false);
        SetAnchors(optionsGroup.GetComponent<RectTransform>(), new Vector2(0.05f, 0.23f), new Vector2(0.95f, 0.64f));
        var vlg = optionsGroup.GetComponent<VerticalLayoutGroup>();
        vlg.spacing = 16f;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = true;

        var optionButtons = new Button[4];
        var optionLabels = new TMP_Text[4];
        var optionBackgrounds = new Image[4];

        for (int i = 0; i < 4; i++)
        {
            var btn = CreateButton($"BtnPilihan_{i}", optionsGroup.transform, $"{(char)('A' + i)}. Pilihan {i + 1}", new Color(0.91f, 0.94f, 0.88f, 1f), DarkText, 120f);
            var label = btn.GetComponentInChildren<TMP_Text>(true);
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.enableAutoSizing = true;
            label.fontSizeMin = 17f;
            label.fontSizeMax = 25f;
            label.fontStyle = FontStyles.Normal;
            StretchFull(label.rectTransform, 18f);

            optionButtons[i] = btn;
            optionLabels[i] = label;
            optionBackgrounds[i] = btn.GetComponent<Image>();
        }

        var feedbackText = CreateText("FeedbackText", card.transform, "Pilih jawaban yang paling tepat.", 24, FontStyles.Bold, MutedText, TextAlignmentOptions.MidlineLeft, true);
        SetAnchors(feedbackText.rectTransform, new Vector2(0.05f, 0.125f), new Vector2(0.95f, 0.22f));

        var continueBtn = CreateButton("BtnLanjutKuis", card.transform, "Lanjut ke Tahap Berikutnya", PrimaryGreen, Color.white, 120f);
        SetAnchors(continueBtn.GetComponent<RectTransform>(), new Vector2(0.05f, 0.025f), new Vector2(0.95f, 0.115f));
        var continueLabel = continueBtn.GetComponentInChildren<TMP_Text>(true);

        var qSo = new SerializedObject(quizController);
        qSo.FindProperty("modalRoot").objectReferenceValue = overlay;
        qSo.FindProperty("difficultyText").objectReferenceValue = diffText;
        qSo.FindProperty("difficultyBadgeImage").objectReferenceValue = diffBadge.GetComponent<Image>();
        qSo.FindProperty("contextTitleText").objectReferenceValue = contextTitle;
        qSo.FindProperty("questionText").objectReferenceValue = questionText;
        qSo.FindProperty("feedbackText").objectReferenceValue = feedbackText;
        qSo.FindProperty("closeButton").objectReferenceValue = closeBtn;
        qSo.FindProperty("continueButton").objectReferenceValue = continueBtn;
        qSo.FindProperty("continueButtonLabel").objectReferenceValue = continueLabel;

        AssignArray(qSo.FindProperty("optionButtons"), optionButtons);
        AssignArray(qSo.FindProperty("optionLabels"), optionLabels);
        AssignArray(qSo.FindProperty("optionBackgrounds"), optionBackgrounds);
        qSo.ApplyModifiedPropertiesWithoutUndo();

        overlay.SetActive(false);
        return quizController;
    }

    [MenuItem("Tools/Plant AR/Apply Confirm Popups To Scenes", false, 5)]
    public static void ApplyConfirmPopupsToExistingScenes()
    {
        string previousScenePath = EditorSceneManager.GetActiveScene().path;

        ApplyConfirmPopupToScene(
            MenuScenePath,
            "MenuCanvas",
            "BtnKeluar",
            "Keluar Aplikasi?",
            "Apakah Anda yakin ingin keluar dari aplikasi Plant AR?",
            "Ya, Keluar",
            "Batal",
            sf => sf.QuitApp);

        ApplyConfirmPopupToScene(
            ARScenePath,
            "ARCanvas",
            "BtnKembali",
            "Kembali ke Menu?",
            "Progres kuis pada sesi AR saat ini akan direset jika kembali ke menu utama.\n\nYakin ingin kembali ke menu?",
            "Ya, ke Menu",
            "Batal",
            sf => sf.GoToMenu);

        if (!string.IsNullOrEmpty(previousScenePath) && File.Exists(previousScenePath))
            EditorSceneManager.OpenScene(previousScenePath, OpenSceneMode.Single);

        AssetDatabase.SaveAssets();
        Debug.Log("[Plant AR] Pop-up konfirmasi berhasil diterapkan ke scene Menu dan AR tanpa mengubah UI lain.");
    }

    private static void ApplyConfirmPopupToScene(
        string scenePath,
        string canvasName,
        string triggerButtonName,
        string title,
        string message,
        string confirmLabel,
        string cancelLabel,
        Func<SceneFlow, UnityAction> targetActionSelector)
    {
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        var canvasGo = GameObject.Find(canvasName);
        if (canvasGo == null)
        {
            var foundCanvas = UnityEngine.Object.FindFirstObjectByType<Canvas>();
            if (foundCanvas != null) canvasGo = foundCanvas.gameObject;
        }

        var sceneFlow = UnityEngine.Object.FindFirstObjectByType<SceneFlow>();
        if (canvasGo == null || sceneFlow == null)
        {
            Debug.LogError($"[Plant AR] Canvas atau SceneFlow tidak ditemukan di {scenePath}");
            return;
        }

        // Hapus popup lama jika sudah ada agar idempoten saat dijalankan ulang.
        var existingOverlay = canvasGo.transform.Find("ConfirmModalOverlay");
        if (existingOverlay != null)
            UnityEngine.Object.DestroyImmediate(existingOverlay.gameObject);

        var existingController = canvasGo.GetComponent<ConfirmPopupPanel>();
        if (existingController != null)
            UnityEngine.Object.DestroyImmediate(existingController);

        var popup = CreateConfirmDialogModal(
            canvasGo.transform,
            title,
            message,
            confirmLabel,
            cancelLabel,
            targetActionSelector(sceneFlow));

        // Pastikan overlay berada paling depan (sibling terakhir) di Canvas.
        var overlayTransform = canvasGo.transform.Find("ConfirmModalOverlay");
        if (overlayTransform != null)
            overlayTransform.SetAsLastSibling();

        Button triggerBtn = null;
        foreach (var btn in canvasGo.GetComponentsInChildren<Button>(true))
        {
            if (btn.name == triggerButtonName)
            {
                triggerBtn = btn;
                break;
            }
        }

        if (triggerBtn != null)
        {
            while (triggerBtn.onClick.GetPersistentEventCount() > 0)
                UnityEventTools.RemovePersistentListener(triggerBtn.onClick, 0);

            UnityEventTools.AddPersistentListener(triggerBtn.onClick, popup.OpenDefault);
            EditorUtility.SetDirty(triggerBtn);
        }
        else
        {
            Debug.LogWarning($"[Plant AR] Tombol '{triggerButtonName}' tidak ditemukan di {scenePath}");
        }

        EditorUtility.SetDirty(popup);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, scenePath);
    }

    private static ConfirmPopupPanel CreateConfirmDialogModal(
        Transform canvasTransform,
        string defaultTitle,
        string defaultMessage,
        string defaultConfirmLabel,
        string defaultCancelLabel,
        UnityAction confirmCallback)
    {
        var controller = canvasTransform.gameObject.AddComponent<ConfirmPopupPanel>();

        var overlay = CreatePanel("ConfirmModalOverlay", canvasTransform, new Color(0.05f, 0.09f, 0.06f, 0.78f));
        StretchFull(overlay.GetComponent<RectTransform>());
        overlay.GetComponent<Image>().raycastTarget = true;

        var card = CreatePanel("ConfirmCard", overlay.transform, CreamBg);
        SetAnchors(card.GetComponent<RectTransform>(), new Vector2(0.07f, 0.35f), new Vector2(0.93f, 0.65f));
        var outline = card.AddComponent<UnityEngine.UI.Outline>();
        outline.effectColor = new Color(0.118f, 0.314f, 0.196f, 0.45f);
        outline.effectDistance = new Vector2(3f, -3f);

        var headerBar = CreatePanel("HeaderBar", card.transform, DarkGreen);
        SetAnchors(headerBar.GetComponent<RectTransform>(), new Vector2(0f, 0.78f), new Vector2(1f, 1f));
        var titleText = CreateText("ConfirmTitle", headerBar.transform, defaultTitle, 36, FontStyles.Bold, Color.white, TextAlignmentOptions.Center, true);
        titleText.fontSizeMin = 24f;
        titleText.fontSizeMax = 38f;
        StretchFull(titleText.rectTransform, 16f);

        var messageText = CreateText("ConfirmMessage", card.transform, defaultMessage, 28, FontStyles.Normal, DarkText, TextAlignmentOptions.Center, true);
        messageText.fontSizeMin = 20f;
        messageText.fontSizeMax = 30f;
        SetAnchors(messageText.rectTransform, new Vector2(0.07f, 0.31f), new Vector2(0.93f, 0.74f));

        var buttonRow = new GameObject("ButtonRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        buttonRow.transform.SetParent(card.transform, false);
        SetAnchors(buttonRow.GetComponent<RectTransform>(), new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.27f));
        var hlg = buttonRow.GetComponent<HorizontalLayoutGroup>();
        hlg.spacing = 24f;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = true;
        hlg.childForceExpandHeight = true;

        var cancelBtn = CreateButton("BtnKonfirmasiBatal", buttonRow.transform, defaultCancelLabel, SecondaryGreen, Color.white, 120f);
        var cancelLabel = cancelBtn.GetComponentInChildren<TMP_Text>(true);
        cancelLabel.enableAutoSizing = true;
        cancelLabel.fontSizeMin = 22f;
        cancelLabel.fontSizeMax = 32f;

        var confirmBtn = CreateButton("BtnKonfirmasiYa", buttonRow.transform, defaultConfirmLabel, new Color(0.68f, 0.24f, 0.21f, 1f), Color.white, 120f);
        var confirmLabel = confirmBtn.GetComponentInChildren<TMP_Text>(true);
        confirmLabel.enableAutoSizing = true;
        confirmLabel.fontSizeMin = 22f;
        confirmLabel.fontSizeMax = 32f;

        var so = new SerializedObject(controller);
        so.FindProperty("modalRoot").objectReferenceValue = overlay;
        so.FindProperty("titleText").objectReferenceValue = titleText;
        so.FindProperty("messageText").objectReferenceValue = messageText;
        so.FindProperty("confirmButton").objectReferenceValue = confirmBtn;
        so.FindProperty("confirmButtonLabel").objectReferenceValue = confirmLabel;
        so.FindProperty("cancelButton").objectReferenceValue = cancelBtn;
        so.FindProperty("cancelButtonLabel").objectReferenceValue = cancelLabel;
        so.FindProperty("defaultTitle").stringValue = defaultTitle;
        so.FindProperty("defaultMessage").stringValue = defaultMessage;
        so.FindProperty("defaultConfirmLabel").stringValue = defaultConfirmLabel;
        so.FindProperty("defaultCancelLabel").stringValue = defaultCancelLabel;
        so.ApplyModifiedPropertiesWithoutUndo();

        if (confirmCallback != null)
            UnityEventTools.AddPersistentListener(GetOnConfirmedEvent(controller), confirmCallback);

        overlay.SetActive(false);
        return controller;
    }

    private static UnityEvent GetOnConfirmedEvent(ConfirmPopupPanel controller)
    {
        var field = typeof(ConfirmPopupPanel).GetField("onConfirmed", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        return field != null ? (UnityEvent)field.GetValue(controller) : null;
    }

    private static void AssignArray<T>(SerializedProperty prop, T[] items) where T : UnityEngine.Object
    {
        prop.arraySize = items.Length;
        for (int i = 0; i < items.Length; i++)
            prop.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
    }

    private static void CreateVuforiaARCamera()
    {
        Selection.activeGameObject = null;
        EditorApplication.ExecuteMenuItem("GameObject/Vuforia Engine/AR Camera");

        var vb = UnityEngine.Object.FindFirstObjectByType<VuforiaBehaviour>();
        GameObject arCamGo = vb != null ? vb.gameObject : Selection.activeGameObject;

        if (arCamGo == null)
        {
            arCamGo = new GameObject("ARCamera", typeof(Camera), typeof(AudioListener), typeof(VuforiaBehaviour), typeof(DefaultInitializationErrorHandler));
        }

        arCamGo.name = "ARCamera";
        arCamGo.tag = "MainCamera";

        var cam = arCamGo.GetComponent<Camera>();
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 50f;
        }
    }

    private static Dictionary<string, Vector2> LoadVuforiaXmlTargets()
    {
        var map = new Dictionary<string, Vector2>(StringComparer.OrdinalIgnoreCase);
        string xmlFullPath = Path.Combine("Assets/StreamingAssets", VuforiaDataSetPath);
        if (!File.Exists(xmlFullPath))
        {
            Debug.LogWarning($"[Plant AR] File XML Vuforia tidak ditemukan di {xmlFullPath}");
            return map;
        }

        var doc = new XmlDocument();
        doc.Load(xmlFullPath);
        var nodes = doc.SelectNodes("//ImageTarget");
        if (nodes == null) return map;

        foreach (XmlNode node in nodes)
        {
            string targetName = node.Attributes?["name"]?.Value;
            if (string.IsNullOrEmpty(targetName)) continue;

            Vector2 size = new Vector2(0.1f, 0.1f);
            string sizeAttr = node.Attributes?["size"]?.Value;
            if (!string.IsNullOrEmpty(sizeAttr))
            {
                string[] parts = sizeAttr.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 2 &&
                    float.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float w) &&
                    float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float h) &&
                    w > 0f && h > 0f)
                {
                    size = new Vector2(w, h);
                }
            }
            map[targetName] = size;
        }
        return map;
    }

    private static void CreateVuforiaImageTarget(PlantData data, int index, Dictionary<string, Vector2> xmlTargets)
    {
        if (data == null || string.IsNullOrEmpty(data.id)) return;

        string trackableName = data.GetVuforiaTargetName();
        Vector2 targetSize = new Vector2(0.1f, 0.1f);
        if (xmlTargets != null && xmlTargets.Count > 0)
        {
            if (!xmlTargets.TryGetValue(trackableName, out targetSize))
            {
                Debug.LogError($"[Plant AR] Target '{trackableName}' untuk PlantData '{data.id}' tidak ditemukan di {VuforiaDataSetPath}.");
                targetSize = new Vector2(0.1f, 0.1f);
            }
        }

        Selection.activeGameObject = null;
        EditorApplication.ExecuteMenuItem("GameObject/Vuforia Engine/Image Target");

        GameObject targetGo = Selection.activeGameObject;
        if (targetGo == null || targetGo.GetComponent<ImageTargetBehaviour>() == null)
        {
            targetGo = new GameObject($"ImageTarget_{data.id}", typeof(ImageTargetBehaviour));
        }

        targetGo.name = $"ImageTarget_{data.id}";
        // Susun posisi di Editor agar mudah diperiksa; di runtime posisi mengikuti marker.
        int col = index % 5;
        int row = index / 5;
        targetGo.transform.position = new Vector3(col * 0.25f, 0f, -row * 0.25f);

        // Hapus DefaultObserverEventHandler bawaan agar tidak bentrok dengan VuforiaPlantTargetHandler.
        var defaultHandler = targetGo.GetComponent<DefaultObserverEventHandler>();
        if (defaultHandler != null)
            UnityEngine.Object.DestroyImmediate(defaultHandler);

        var itb = targetGo.GetComponent<ImageTargetBehaviour>();
        if (itb != null)
        {
            float aspect = targetSize.x > 0f ? targetSize.y / targetSize.x : 1f;
            var so = new SerializedObject(itb);
            SetPropString(so, "mDataSetPath", VuforiaDataSetPath);
            SetPropString(so, "mTrackableName", trackableName);
            SetPropInt(so, "mImageTargetType", 0); // PREDEFINED (From Database)
            SetPropFloat(so, "mWidth", targetSize.x);
            SetPropFloat(so, "mHeight", targetSize.y);
            SetPropFloat(so, "mAspectRatio", aspect);
            SetPropInt(so, "mMotionHint", 1);
            SetPropInt(so, "mTrackingOptimization", 0);
            SetPropBool(so, "mTrackingOptimizationNeedsUpgrade", false);
            SetPropBool(so, "mInitializedInEditor", true);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(itb);
        }

        GameObject plantInstance = null;
        if (data.prefab != null)
        {
            plantInstance = (GameObject)PrefabUtility.InstantiatePrefab(data.prefab, targetGo.transform);
            plantInstance.transform.localPosition = Vector3.zero;
            plantInstance.transform.localRotation = Quaternion.identity;
            plantInstance.SetActive(false);
        }

        var handler = targetGo.AddComponent<VuforiaPlantTargetHandler>();
        handler.Setup(data, plantInstance);
    }

    private static void SetPropString(SerializedObject so, string name, string val)
    {
        var p = so.FindProperty(name);
        if (p != null) p.stringValue = val;
    }

    private static void SetPropInt(SerializedObject so, string name, int val)
    {
        var p = so.FindProperty(name);
        if (p != null) p.intValue = val;
    }

    private static void SetPropFloat(SerializedObject so, string name, float val)
    {
        var p = so.FindProperty(name);
        if (p != null) p.floatValue = val;
    }

    private static void SetPropBool(SerializedObject so, string name, bool val)
    {
        var p = so.FindProperty(name);
        if (p != null) p.boolValue = val;
    }

    private static void BuildCreditsScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        camGo.tag = "MainCamera";
        var cam = camGo.GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = CreamBg;

        CreateEventSystem();
        EnsureAudioManagerInScene();
        var sceneFlow = new GameObject("SceneFlow").AddComponent<SceneFlow>();

        var canvas = CreatePortraitCanvas("CreditsCanvas");
        var bg = CreatePanel("Background", canvas.transform, CreamBg);
        StretchFull(bg.GetComponent<RectTransform>());

        var title = CreateText("Title", bg.transform, "CREDITS & LISENSI ASET", 52, FontStyles.Bold, DarkGreen, TextAlignmentOptions.Center);
        SetAnchors(title.rectTransform, new Vector2(0.06f, 0.84f), new Vector2(0.94f, 0.94f));

        string creditsBody = LoadCreditsBody();
        var body = CreateText("CreditsBody", bg.transform, creditsBody, 26, FontStyles.Normal, DarkText, TextAlignmentOptions.TopLeft, true);
        SetAnchors(body.rectTransform, new Vector2(0.08f, 0.20f), new Vector2(0.92f, 0.82f));

        var backBtn = CreateButton("BtnKembali", bg.transform, "Kembali ke Menu", PrimaryGreen, Color.white, 130f);
        SetAnchors(backBtn.GetComponent<RectTransform>(), new Vector2(0.15f, 0.05f), new Vector2(0.85f, 0.15f));
        UnityEventTools.AddPersistentListener(backBtn.onClick, sceneFlow.GoToMenu);

        EditorSceneManager.SaveScene(scene, CreditsScenePath);
    }

    private static string LoadCreditsBody()
    {
        if (File.Exists(CreditsMarkdownPath))
            return File.ReadAllText(CreditsMarkdownPath);

        return
            "Seluruh model 3D (.blend/.fbx), marker prosedural, kode program, dan desain UI pada aplikasi ini dibuat sendiri oleh tim proyek.\n\n" +
            "Font default: LiberationSans SDF (TextMeshPro / Unity).\n" +
            "AR Tracking SDK: Vuforia Engine 11.4.4 (PTC Inc.) - https://developer.vuforia.com/ (Vuforia Basic License).";
    }

    private static List<PlantData> LoadAllPlantData()
    {
        var list = new List<PlantData>();
        foreach (string guid in AssetDatabase.FindAssets("t:PlantData", new[] { "Assets/Data" }))
        {
            var data = AssetDatabase.LoadAssetAtPath<PlantData>(AssetDatabase.GUIDToAssetPath(guid));
            if (data != null)
                list.Add(data);
        }
        list.Sort((a, b) => string.Compare(a.id, b.id, StringComparison.OrdinalIgnoreCase));
        return list;
    }

    private static void EnsureAudioManagerInScene()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AudioManagerPrefabPath);
        if (prefab == null)
        {
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
                AssetDatabase.CreateFolder("Assets", "Prefabs");

            var temp = new GameObject("AudioManager", typeof(AudioManager));
            try
            {
                prefab = PrefabUtility.SaveAsPrefabAsset(temp, AudioManagerPrefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(temp);
            }
        }

        if (prefab != null)
            PrefabUtility.InstantiatePrefab(prefab);
    }

    private static void CreateEventSystem()
    {
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
    }

    private static Canvas CreatePortraitCanvas(string name)
    {
        var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        return canvas;
    }

    private static GameObject CreatePanel(string name, Transform parent, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        go.GetComponent<Image>().color = color;
        return go;
    }

    private static TMP_Text CreateText(string name, Transform parent, string text, float fontSize, FontStyles style, Color color, TextAlignmentOptions align, bool autoSize = false)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = align;
        tmp.enableWordWrapping = true;
        if (autoSize)
        {
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 16f;
            tmp.fontSizeMax = fontSize;
        }
        return tmp;
    }

    private static Button CreateButton(string name, Transform parent, string label, Color bgColor, Color textColor, float minHeight)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
        go.transform.SetParent(parent, false);
        go.GetComponent<Image>().color = bgColor;

        var le = go.GetComponent<LayoutElement>();
        le.minHeight = minHeight;
        le.preferredHeight = minHeight;

        var rect = go.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(rect.sizeDelta.x, minHeight);

        var tmp = CreateText("Text", go.transform, label, 34, FontStyles.Bold, textColor, TextAlignmentOptions.Center);
        StretchFull(tmp.rectTransform, 12f);

        return go.GetComponent<Button>();
    }

    private static void SetAnchors(RectTransform rect, Vector2 min, Vector2 max)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void StretchFull(RectTransform rect, float padding = 0f)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(padding, padding);
        rect.offsetMax = new Vector2(-padding, -padding);
    }
}
