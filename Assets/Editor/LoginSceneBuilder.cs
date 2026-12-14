using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Samples.SpatialKeyboard;
using UnityEngine.XR.Interaction.Toolkit.UI;

/// <summary>
/// Menu: Tools > CA3 > Build Login Scene.
/// Builds Assets/Scenes/LoginScene.unity: a VR scene with a floating (diegetic) login panel,
/// TMP input fields, an error message and a 3D log in button, then puts it first in Build Settings.
/// </summary>
public static class LoginSceneBuilder
{
    private const string ScenePath = "Assets/Scenes/LoginScene.unity";
    private const string NextScenePath = "Assets/Scenes/SampleScene.unity";
    private const string MaterialFolder = "Assets/Materials";
    private const string XROriginPrefabPath =
        "Assets/Samples/XR Interaction Toolkit/3.5.1/Starter Assets/Prefabs/XR Origin (XR Rig).prefab";
    private const string KeyboardManagerPrefabPath =
        "Assets/Samples/XR Interaction Toolkit/3.5.1/Spatial Keyboard/Prefabs/XRI Global Keyboard Manager.prefab";
    private const string ClickSoundPath = "Assets/VRTemplateAssets/Audio/Button_22_click.wav";

    // Panel placement (metres). The XR rig stands at the origin facing +Z.
    private static readonly Vector3 PanelPosition = new Vector3(0f, 1.55f, 1.6f);
    private static readonly Vector3 ButtonPosition = new Vector3(0f, 1.0f, 1.45f);

    [MenuItem("Tools/CA3/Build Login Scene")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // --- Environment ---
        var lightGO = new GameObject("Directional Light");
        var light = lightGO.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.2f;
        lightGO.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
        floor.name = "Floor";
        floor.transform.localScale = new Vector3(3f, 1f, 3f);
        floor.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("LoginFloor", new Color(0.22f, 0.24f, 0.28f));

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.55f, 0.6f, 0.7f);
        RenderSettings.ambientEquatorColor = new Color(0.35f, 0.37f, 0.42f);
        RenderSettings.ambientGroundColor = new Color(0.15f, 0.15f, 0.17f);

        // --- XR ---
        new GameObject("XR Interaction Manager").AddComponent<XRInteractionManager>();

        var eventSystemGO = new GameObject("EventSystem");
        eventSystemGO.AddComponent<EventSystem>();
        eventSystemGO.AddComponent<XRUIInputModule>();

        Camera xrCamera = null;
        var xrOriginPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(XROriginPrefabPath);
        if (xrOriginPrefab != null)
        {
            var xrOrigin = (GameObject)PrefabUtility.InstantiatePrefab(xrOriginPrefab, scene);
            xrOrigin.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            xrCamera = xrOrigin.GetComponentInChildren<Camera>(true);
        }
        else
        {
            Debug.LogError($"[CA3] XR Origin prefab not found at {XROriginPrefabPath}. Add an XR Origin manually.");
        }

        // --- Diegetic login panel (world-space canvas) ---
        var canvasGO = new GameObject("Login Panel", typeof(RectTransform));
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = xrCamera;
        canvasGO.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 10f;
        // XR controllers/hands use the TrackedDeviceGraphicRaycaster; the standard GraphicRaycaster is also
        // needed so the XR Interaction Simulator's point-and-click recognises the panel as world-space UI.
        canvasGO.AddComponent<GraphicRaycaster>();
        canvasGO.AddComponent<TrackedDeviceGraphicRaycaster>();

        var canvasRect = (RectTransform)canvasGO.transform;
        canvasRect.sizeDelta = new Vector2(700f, 520f);
        canvasRect.position = PanelPosition;
        canvasRect.localScale = Vector3.one * 0.0016f; // 700px -> ~1.1m wide

        var background = CreateUIObject("Background", canvasRect);
        Stretch(background);
        var bgImage = background.gameObject.AddComponent<Image>();
        bgImage.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
        bgImage.type = Image.Type.Sliced;
        bgImage.color = new Color(0.08f, 0.1f, 0.14f, 0.92f);

        var title = CreateText("Title", canvasRect, "VR Login", 64, FontStyles.Bold, TextAlignmentOptions.Center);
        Place(title.rectTransform, new Vector2(0f, 190f), new Vector2(640f, 90f));

        var subtitle = CreateText("Subtitle", canvasRect, "Enter your details, then press the button below",
            26, FontStyles.Normal, TextAlignmentOptions.Center);
        subtitle.color = new Color(0.75f, 0.8f, 0.9f);
        Place(subtitle.rectTransform, new Vector2(0f, 130f), new Vector2(640f, 40f));

        var usernameLabel = CreateText("Username Label", canvasRect, "Username", 28, FontStyles.Bold, TextAlignmentOptions.Left);
        Place(usernameLabel.rectTransform, new Vector2(0f, 80f), new Vector2(560f, 36f));
        var usernameInput = CreateInputField("Username Input", canvasRect, "Enter username...", false);
        Place((RectTransform)usernameInput.transform, new Vector2(0f, 35f), new Vector2(560f, 60f));

        var passwordLabel = CreateText("Password Label", canvasRect, "Password", 28, FontStyles.Bold, TextAlignmentOptions.Left);
        Place(passwordLabel.rectTransform, new Vector2(0f, -25f), new Vector2(560f, 36f));
        var passwordInput = CreateInputField("Password Input", canvasRect, "Enter password...", true);
        Place((RectTransform)passwordInput.transform, new Vector2(0f, -70f), new Vector2(560f, 60f));

        var message = CreateText("Message Text", canvasRect, "Incorrect password. Please try again.",
            30, FontStyles.Bold, TextAlignmentOptions.Center);
        message.color = new Color(1f, 0.35f, 0.35f);
        Place(message.rectTransform, new Vector2(0f, -150f), new Vector2(640f, 50f));

        var hint = CreateText("Hint", canvasRect, "Hint: the password is itd2025", 22, FontStyles.Italic, TextAlignmentOptions.Center);
        hint.color = new Color(0.55f, 0.6f, 0.7f);
        Place(hint.rectTransform, new Vector2(0f, -215f), new Vector2(640f, 34f));

        // --- VR keyboard: selecting an input field opens a floating spatial keyboard ---
        var keyboardPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(KeyboardManagerPrefabPath);
        if (keyboardPrefab != null)
            PrefabUtility.InstantiatePrefab(keyboardPrefab, scene);
        else
            Debug.LogError($"[CA3] Spatial keyboard prefab not found at {KeyboardManagerPrefabPath}.");
        AttachKeyboard(usernameInput);
        AttachKeyboard(passwordInput);

        // --- Login logic ---
        var managerGO = new GameObject("Login Manager");
        var manager = managerGO.AddComponent<LoginManager>();
        var managerSO = new SerializedObject(manager);
        managerSO.FindProperty("usernameInput").objectReferenceValue = usernameInput;
        managerSO.FindProperty("passwordInput").objectReferenceValue = passwordInput;
        managerSO.FindProperty("messageText").objectReferenceValue = message;
        managerSO.FindProperty("sceneToLoad").stringValue = Path.GetFileNameWithoutExtension(NextScenePath);
        managerSO.ApplyModifiedPropertiesWithoutUndo();

        // --- 3D log in button (not a UI button) ---
        var button = Build3DButton(manager);
        button.transform.position = ButtonPosition;

        EditorSceneManager.SaveScene(scene, ScenePath);
        AddScenesToBuildSettings();
        Selection.activeGameObject = canvasGO;
        Debug.Log($"[CA3] Built {ScenePath} and set it as the first scene in Build Settings.");
    }

    private static GameObject Build3DButton(LoginManager manager)
    {
        var root = new GameObject("Login Button (3D)");

        // A small stand so the button doesn't float in mid air.
        var stand = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        stand.name = "Stand";
        stand.transform.SetParent(root.transform, false);
        stand.transform.localPosition = new Vector3(0f, -0.5f, 0.06f);
        stand.transform.localScale = new Vector3(0.12f, 0.5f, 0.12f);
        Object.DestroyImmediate(stand.GetComponent<Collider>());
        stand.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("LoginButtonBase", new Color(0.18f, 0.19f, 0.22f));

        var housing = GameObject.CreatePrimitive(PrimitiveType.Cube);
        housing.name = "Housing";
        housing.transform.SetParent(root.transform, false);
        housing.transform.localPosition = new Vector3(0f, 0f, 0.04f);
        housing.transform.localScale = new Vector3(0.32f, 0.12f, 0.06f);
        Object.DestroyImmediate(housing.GetComponent<Collider>()); // only the cap is pressable
        housing.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("LoginButtonBase", new Color(0.18f, 0.19f, 0.22f));

        var cap = new GameObject("Cap");
        cap.transform.SetParent(root.transform, false);
        cap.transform.localPosition = new Vector3(0f, 0f, -0.01f);

        var capMesh = GameObject.CreatePrimitive(PrimitiveType.Cube);
        capMesh.name = "Cap Mesh";
        capMesh.transform.SetParent(cap.transform, false);
        capMesh.transform.localScale = new Vector3(0.27f, 0.085f, 0.04f);
        var capRenderer = capMesh.GetComponent<Renderer>();
        capRenderer.sharedMaterial = GetOrCreateMaterial("LoginButtonCap", Color.white);

        var labelGO = new GameObject("Label", typeof(RectTransform));
        labelGO.transform.SetParent(cap.transform, false);
        labelGO.transform.localPosition = new Vector3(0f, 0f, -0.0205f);
        var label = labelGO.AddComponent<TextMeshPro>();
        label.text = "LOG IN";
        label.fontSize = 0.5f;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.Center;
        label.color = Color.white;
        label.rectTransform.sizeDelta = new Vector2(0.26f, 0.08f);

        var audio = root.AddComponent<AudioSource>();
        audio.playOnAwake = false;
        audio.spatialBlend = 1f;
        audio.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(ClickSoundPath);

        var interactable = root.AddComponent<XRSimpleInteractable>();
        interactable.colliders.Clear();
        interactable.colliders.Add(capMesh.GetComponent<Collider>());

        var physicalButton = root.AddComponent<PhysicalButton>();
        var so = new SerializedObject(physicalButton);
        so.FindProperty("buttonCap").objectReferenceValue = cap.transform;
        so.FindProperty("capRenderer").objectReferenceValue = capRenderer;
        so.FindProperty("clickSound").objectReferenceValue = audio;
        so.ApplyModifiedPropertiesWithoutUndo();

        UnityEventTools.AddPersistentListener(physicalButton.onPressed, manager.AttemptLogin);
        return root;
    }

    private static void AttachKeyboard(TMP_InputField field)
    {
        var display = field.gameObject.AddComponent<XRKeyboardDisplay>();
        var so = new SerializedObject(display);
        so.FindProperty("m_InputField").objectReferenceValue = field;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ---------- helpers ----------

    private static RectTransform CreateUIObject(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static void Place(RectTransform rt, Vector2 position, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
        rt.localRotation = Quaternion.identity;
        rt.localScale = Vector3.one;
    }

    private static TextMeshProUGUI CreateText(string name, Transform parent, string text, float size,
        FontStyles style, TextAlignmentOptions alignment)
    {
        var rt = CreateUIObject(name, parent);
        var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.fontStyle = style;
        tmp.alignment = alignment;
        tmp.color = Color.white;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static TMP_InputField CreateInputField(string name, Transform parent, string placeholder, bool isPassword)
    {
        var resources = new TMP_DefaultControls.Resources
        {
            inputField = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/InputFieldBackground.psd")
        };
        var go = TMP_DefaultControls.CreateInputField(resources);
        go.name = name;
        go.transform.SetParent(parent, false);

        var field = go.GetComponent<TMP_InputField>();
        field.contentType = isPassword ? TMP_InputField.ContentType.Password : TMP_InputField.ContentType.Standard;
        field.lineType = TMP_InputField.LineType.SingleLine;
        field.pointSize = 30;
        if (isPassword)
            field.asteriskChar = '*';

        if (field.placeholder is TMP_Text placeholderText)
            placeholderText.text = placeholder;

        return field;
    }

    private static Material GetOrCreateMaterial(string name, Color color)
    {
        if (!AssetDatabase.IsValidFolder(MaterialFolder))
            AssetDatabase.CreateFolder("Assets", "Materials");

        string path = $"{MaterialFolder}/{name}.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat != null)
            return mat;

        var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        mat = new Material(shader);
        mat.SetColor("_BaseColor", color);
        mat.color = color;
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    private static void AddScenesToBuildSettings()
    {
        var scenes = new List<EditorBuildSettingsScene>
        {
            new EditorBuildSettingsScene(ScenePath, true),
            new EditorBuildSettingsScene(NextScenePath, true)
        };
        scenes.AddRange(EditorBuildSettings.scenes.Where(s => s.path != ScenePath && s.path != NextScenePath));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
