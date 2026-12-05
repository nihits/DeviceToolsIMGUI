using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;

namespace Anexas.DeviceToolsIMGUI
{
    ///<summary>
    /// This class displays the Hierarchy Panel on Devices.
    ///</summary>
    public class DeviceHierarchyIMGUI : MonoBehaviour
    {
        // Some colors are not available in Unity 2022.

        // Color Preset of @@RGBA(0.5411765f, 0.1686275f, 0.8862746f, 1f)@@
        public static Color color_blueViolet { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new Color(0.5411765f, 0.1686275f, 0.8862746f, 1f); }
        // Color Preset of @@RGBA(0.3921569f, 0.5843138f, 0.9294118f, 1f)@@
        public static Color color_cornflowerBlue { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new Color(0.3921569f, 0.5843138f, 0.9294118f, 1f); }
        // Color Preset of @@RGBA(0.6627451f, 0.6627451f, 0.6627451f, 1f)@@
        public static Color color_darkGray { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new Color(0.6627451f, 0.6627451f, 0.6627451f, 1f); }
        // Color Preset of @@RGBA(1f, 0.5490196f, 0f, 1f)@@
        public static Color color_darkOrange { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new Color(1f, 0.5490196f, 0f, 1f); }
        // Color Preset of @@RGBA(1f, 0.4117647f, 0.7058824f, 1f)@@
        public static Color color_hotPink { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new Color(1f, 0.4117647f, 0.7058824f, 1f); }
        // Color Preset of @@RGBA(0.8274511f, 0.8274511f, 0.8274511f, 1f)@@
        public static Color color_lightGray { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new Color(0.8274511f, 0.8274511f, 0.8274511f, 1f); }
        // Color Preset of @@RGBA(1f, 0.6470588f, 0f, 1f)@@
        public static Color color_orange { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new Color(1f, 0.6470588f, 0f, 1f); }
        // Color Preset of @@RGBA(1f, 0.2705882f, 0f, 1f)@@
        public static Color color_orangeRed { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new Color(1f, 0.2705882f, 0f, 1f); }
        // Color Preset of @@RGBA(0.254902f, 0.4117647f, 0.882353f, 1f)@@
        public static Color color_royalBlue { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new Color(0.254902f, 0.4117647f, 0.882353f, 1f); }
        // Color Preset of @@RGBA(0.8627452f, 0.1921569f, 0.1960784f, 1f)@@
        public static Color color_softRed { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new Color(0.8627452f, 0.1921569f, 0.1960784f, 1f); }

        private static DeviceHierarchyIMGUI _instance = null;
        public static DeviceHierarchyIMGUI Instance
        {
            get
            {
                if (_instance == null)
                {
                    GameObject deviceHierarchyIMGUI = new GameObject("DeviceHierarchyIMGUI");
                    _instance = deviceHierarchyIMGUI.AddComponent<DeviceHierarchyIMGUI>();
                    deviceHierarchyIMGUI.hideFlags = HideFlags.HideInHierarchy;
                    GameObject.DontDestroyOnLoad(deviceHierarchyIMGUI);
                }
                return _instance;
            }
        }

        private bool _show = false;
        public bool Show
        {
            get { return _show; }
            set
            {
                if (_show != value)
                {
                    SelectGameObject(value);
                    if (value)
                    {
                        _originalVSync = QualitySettings.vSyncCount;
                        _originalTargetFrameRate = Application.targetFrameRate;
                    }
                    else
                    {
                        QualitySettings.vSyncCount = _originalVSync;
                        Application.targetFrameRate = _originalTargetFrameRate;
                    }
                    //_minimize = false;
                }
                _show = value;
            }
        }

        private bool _minimize = false;
        private bool _minFPSVertical = false;

        static private Scene EMPTY_SCENE = new Scene();

        static private string MAIN_COLOR = "_Color";
        static private string MAIN_TEXTURE = "_MainTex";

        static private string SCENE_LEFT = "\u005B";
        static private string SCENE_RIGHT = "\u005D";

        static private string BLACK_LEFT_TRIANGLE = "\u25C0";
        static private string BLACK_RIGHT_TRIANGLE = "\u25B6";
        static private string BLACK_DOWN_TRIANGLE = "\u25BC";

        static private string WHITE_LEFT_TRIANGLE = "\u25C1";
        static private string WHITE_RIGHT_TRIANGLE = "\u25B7";

        static private string COMPONENT_HANDLER_EXTERNAL_CLASS_NAME = "DeviceHierarchyIMGUIComponentHandlerExternal";
        static private string COMPONENT_HANDLER_METHOD_NAME = "HandleComponent";

        private Scene _dontDestroyOnLoadScene;
        private Scene _currentScene = EMPTY_SCENE;
        private GameObject _currentGameObject = null;
        private Component _currentComponent = null;
        private Vector2 _scrollPosition;

        private Color CURRENT_GAME_OBJECT_COLOR = color_orange;
        private Color CURRENT_GAME_OBJECT_ACTIVE_COLOR = color_orange;
        private Color CURRENT_GAME_OBJECT_INACTIVE_COLOR = color_orangeRed;
        private Color CURRENT_COMPONENT_ENABLED_COLOR = color_cornflowerBlue;
        private Color CURRENT_COMPONENT_DISABLED_COLOR = color_royalBlue;

        private bool _showCurrentGameObjectInColor = true;

        struct MaterialProperties
        {
            public Color color;
            public Texture mainTexture;
        }

        private List<MaterialProperties> _oldGameObjectMaterialProperties = new List<MaterialProperties>();

        protected void Awake()
        {
            GameObject tempGo = new GameObject();
            DontDestroyOnLoad(tempGo);
            _dontDestroyOnLoadScene = tempGo.scene;
            Destroy(tempGo);
        }

        public bool IsCursorLockModeModified { get; private set; } = false;
        private CursorLockMode _oldCursorLockMode = CursorLockMode.None;

        void SelectGameObject(bool showCurrentGameObjectInColorNow)
        {
            if (_currentGameObject != null)
            {
                Renderer ren = _currentGameObject.GetComponent<Renderer>();
                if (ren != null)
                {
                    if (!showCurrentGameObjectInColorNow)
                    {
                        for (int i = 0; i < ren.materials.Length && i < _oldGameObjectMaterialProperties.Count; i++)
                        {
                            if (ren.materials[i].HasColor(MAIN_COLOR))
                                ren.materials[i].color = _oldGameObjectMaterialProperties[i].color;
                            if (ren.materials[i].HasTexture(MAIN_TEXTURE))
                                ren.materials[i].mainTexture = _oldGameObjectMaterialProperties[i].mainTexture;
                        }
                    }
                    else
                    {
                        _oldGameObjectMaterialProperties.Clear();
                        for (int i = 0; i < ren.materials.Length; i++)
                        {
                            MaterialProperties matProps = new MaterialProperties();

                            if (ren.materials[i].HasColor(MAIN_COLOR))
                                matProps.color = ren.materials[i].color;
                            if (ren.materials[i].HasTexture(MAIN_TEXTURE))
                                matProps.mainTexture = ren.materials[i].mainTexture;
                            _oldGameObjectMaterialProperties.Add(matProps);

                            if (_showCurrentGameObjectInColor)
                            {
                                if (ren.materials[i].HasColor(MAIN_COLOR))
                                    ren.materials[i].color = CURRENT_GAME_OBJECT_COLOR;
                                if (ren.materials[i].HasTexture(MAIN_TEXTURE))
                                    ren.materials[i].mainTexture = null;
                            }
                        }
                    }
                }
            }
        }

        protected void OnGUI()
        {
            if (!_show)
            {
                if (IsCursorLockModeModified)
                {
                    Cursor.lockState = _oldCursorLockMode;
                    _oldCursorLockMode = CursorLockMode.None;
                    IsCursorLockModeModified = false;
                }
                return;
            }

            if (!IsCursorLockModeModified)
            {
                _oldCursorLockMode = Cursor.lockState;
                IsCursorLockModeModified = true;
            }

            Cursor.lockState = CursorLockMode.None;

            int fontSize = (int)((Screen.safeArea.width + Screen.safeArea.height) * (3.0f + Screen.safeArea.width/Screen.safeArea.height) / 300.0f);

            GUIStyle labelStyle = GUI.skin.label;
            GUIStyle labelStyle_Backup = new GUIStyle(labelStyle);
            labelStyle.fontSize = fontSize;
            labelStyle.wordWrap = false;
            labelStyle.padding.left = fontSize / 5;
            labelStyle.padding.right = fontSize / 5;
            labelStyle.stretchWidth = false;
            GUIStyle buttonStyle = GUI.skin.button;
            GUIStyle buttonStyle_Backup = new GUIStyle(buttonStyle);
            buttonStyle.fontSize = fontSize;
            buttonStyle.wordWrap = false;
            GUIStyle toggleStyle = GUI.skin.toggle;
            GUIStyle toggleStyle_Backup = new GUIStyle(toggleStyle);
            toggleStyle.fontSize = fontSize;
            toggleStyle.wordWrap = false;
            toggleStyle.fixedWidth = fontSize * 1.5f;
            toggleStyle.fixedHeight = fontSize * 1.5f;
            toggleStyle.border = new RectOffset(0, 0, 0, 0);
            toggleStyle.imagePosition = ImagePosition.ImageOnly;
            GUIStyle textFieldStyle = GUI.skin.textField;
            GUIStyle textFieldStyle_Backup = new GUIStyle(textFieldStyle);
            textFieldStyle.fontSize = fontSize;
            textFieldStyle.fontStyle = FontStyle.Normal;
            textFieldStyle.wordWrap = false;
            GUIStyle horizontalScrollbarStyle = GUI.skin.horizontalScrollbar;
            GUIStyle horizontalScrollbarStyle_Backup = new GUIStyle(horizontalScrollbarStyle);
            horizontalScrollbarStyle.fixedHeight = fontSize;
            GUIStyle horizontalScrollbarThumbStyle = GUI.skin.horizontalScrollbarThumb;
            GUIStyle horizontalScrollbarThumbStyle_Backup = new GUIStyle(horizontalScrollbarThumbStyle);
            horizontalScrollbarThumbStyle.fixedHeight = fontSize;
            GUIStyle verticalScrollbarStyle = GUI.skin.verticalScrollbar;
            GUIStyle verticalScrollbarStyle_Backup = new GUIStyle(verticalScrollbarStyle);
            verticalScrollbarStyle.fixedWidth = fontSize;
            GUIStyle verticalScrollbarThumbStyle = GUI.skin.verticalScrollbarThumb;
            GUIStyle verticalScrollbarThumbStyle_Backup = new GUIStyle(verticalScrollbarThumbStyle);
            verticalScrollbarThumbStyle.fixedWidth = fontSize;

            float verticalPadding = Screen.height - Screen.safeArea.height - Screen.safeArea.y;
            float horizontalPadding = Screen.safeArea.x;

            GUILayout.Space(verticalPadding);

            using (var horizontalScope = new GUILayout.HorizontalScope("box"))
            {
                GUILayout.Space(horizontalPadding);

                Color oldColor = GUI.color;
                GUI.color = color_softRed;
                _show = GUILayout.Toggle(_show, string.Empty);
                GUI.color = oldColor;
                if (!_show)
                {
                    SelectGameObject(false);
                    QualitySettings.vSyncCount = _originalVSync;
                    Application.targetFrameRate = _originalTargetFrameRate;
                    //_minimize = false;
                    goto ResetStylesAndReturn;
                }

                FontStyle oldFontStyle = labelStyle.fontStyle;
                labelStyle.fontStyle = FontStyle.Bold;
                GUILayout.Label("\u24BD");
                labelStyle.fontStyle = oldFontStyle;

                GUI.color = Color.yellow;
                _minimize = !GUILayout.Toggle(!_minimize, string.Empty);
                GUI.color = oldColor;

                if (_minimize)
                {
                    goto ShowFooterAndReturn;
                }

                labelStyle.fontStyle = FontStyle.Bold;
                bool oldStretchWidth = labelStyle.stretchWidth;
                labelStyle.stretchWidth = true;
                GUILayout.Label("Hierarchy");
                labelStyle.stretchWidth = oldStretchWidth;
                labelStyle.fontStyle = oldFontStyle;

                oldColor = GUI.color;
                if (_showCurrentGameObjectInColor)
                {
                    GUI.color = CURRENT_GAME_OBJECT_COLOR;
                }
                bool showCurrentGameObjectInColorNow = GUILayout.Toggle(_showCurrentGameObjectInColor, string.Empty);
                GUI.color = oldColor;
                GUILayout.Label("Show Selected");
                if (showCurrentGameObjectInColorNow != _showCurrentGameObjectInColor)
                {
                    _showCurrentGameObjectInColor = showCurrentGameObjectInColorNow;
                    SelectGameObject(showCurrentGameObjectInColorNow);
                }
            }

            using (var scrollViewScope = new GUILayout.ScrollViewScope(_scrollPosition))
            {
                _scrollPosition = scrollViewScope.scrollPosition;

                // COL 1
                using (var verticalScopeRoot = new GUILayout.VerticalScope("box"))
                {
                    float treeButtonWidth = fontSize * 1.5f;

                    // 1A: ALL SCENES CLOSED
                    if (_currentScene == EMPTY_SCENE || !_currentScene.IsValid() || string.IsNullOrEmpty(_currentScene.name))
                    {
                        buttonStyle.fixedWidth = treeButtonWidth;
                        using (var verticalScope = new GUILayout.VerticalScope("box"))
                        {
                            //1A1: SCENES
                            for (int sceneIndex = 0; sceneIndex < SceneManager.sceneCount; sceneIndex++)
                            {
                                Scene scene = SceneManager.GetSceneAt(sceneIndex);
                                using (var horizontalScope = new GUILayout.HorizontalScope("box"))
                                {
                                    GUILayout.Space(horizontalPadding);

                                    bool sceneHasRootGameObjects = scene.GetRootGameObjects().Length > 0;
                                    if (sceneHasRootGameObjects)
                                    {
                                        if (GUILayout.Button(BLACK_RIGHT_TRIANGLE))
                                        {
                                            _currentScene = scene;

                                            SelectGameObject(false);
                                            _oldGameObjectMaterialProperties.Clear();

                                            _currentGameObject = null;
                                            _currentComponent = null;
                                            _showUntilRecursion = 0;
                                            _showClassIndex = 0;
                                            _showComponentHandlerExternalDetails = false;
                                            goto ResetStylesAndReturn;
                                        }
                                    }

                                    string sceneName = SCENE_LEFT + scene.name + SCENE_RIGHT;
                                    FontStyle oldFontStyle = labelStyle.fontStyle;
                                    if (SceneManager.GetActiveScene() == scene)
                                    {
                                        labelStyle.fontStyle = FontStyle.Bold;
                                    }
                                    GUILayout.Label(sceneName);
                                    labelStyle.fontStyle = oldFontStyle;
                                }
                            }

                            //1A2: DDOL
                            using (var horizontalScope = new GUILayout.HorizontalScope("box"))
                            {
                                GUILayout.Space(horizontalPadding);

                                Scene scene = _dontDestroyOnLoadScene;
                                bool sceneHasRootGameObjects = scene.GetRootGameObjects().Length > 0;
                                if (sceneHasRootGameObjects)
                                {
                                    if (GUILayout.Button(BLACK_RIGHT_TRIANGLE))
                                    {
                                        _currentScene = scene;

                                        SelectGameObject(false);
                                        _oldGameObjectMaterialProperties.Clear();

                                        _currentGameObject = null;
                                        _currentComponent = null;
                                        _showUntilRecursion = 0;
                                        _showClassIndex = 0;
                                        _showComponentHandlerExternalDetails = false;
                                        goto ResetStylesAndReturn;
                                    }
                                }

                                string sceneName = SCENE_LEFT + scene.name + SCENE_RIGHT;
                                GUILayout.Label(sceneName);
                            }
                        }
                        buttonStyle.fixedWidth = 0;
                    }
                    else
                    {
                        //1B: CHOSEN SCENE OPEN, BUT NO GAME OBJECT SELECTED, SHOW ALL ROOT GAME OBJECTS
                        if (!_currentGameObject)
                        {
                            using (var verticalScope = new GUILayout.VerticalScope("box"))
                            {
                                //1B1: SHOW SCENE NAME
                                using (var horizontalScope = new GUILayout.HorizontalScope("box"))
                                {
                                    GUILayout.Space(horizontalPadding);

                                    bool sceneHasRootGameObjects = _currentScene.GetRootGameObjects().Length > 0;
                                    if (sceneHasRootGameObjects)
                                    {
                                        buttonStyle.fixedWidth = treeButtonWidth;
                                        if (GUILayout.Button(BLACK_DOWN_TRIANGLE))
                                        {
                                            buttonStyle.fixedWidth = 0;
                                            _currentScene = EMPTY_SCENE;

                                            SelectGameObject(false);
                                            _oldGameObjectMaterialProperties.Clear();

                                            _currentGameObject = null;
                                            _currentComponent = null;
                                            _showUntilRecursion = 0;
                                            _showClassIndex = 0;
                                            _showComponentHandlerExternalDetails = false;
                                            goto ResetStylesAndReturn;
                                        }
                                        buttonStyle.fixedWidth = 0;
                                    }

                                    FontStyle oldFontStyle = labelStyle.fontStyle;
                                    if (SceneManager.GetActiveScene() == _currentScene)
                                    {
                                        labelStyle.fontStyle = FontStyle.Bold;
                                    }

                                    string sceneName = SCENE_LEFT + _currentScene.name + SCENE_RIGHT;
                                    GUILayout.Label(sceneName);
                                    labelStyle.fontStyle = oldFontStyle;
                                }

                                GameObject[] gameObjects = _currentScene.GetRootGameObjects();
                                for (int goIndex = 0; goIndex < gameObjects.Length; goIndex++)
                                {
                                    GameObject gameObject = gameObjects[goIndex];
                                    if (gameObject != this.gameObject)
                                    {
                                        //1B2: SHOW ALL ROOT GAME OBJECTS
                                        using (var horizontalScope = new GUILayout.HorizontalScope("box"))
                                        {
                                            GUILayout.Space(horizontalPadding);
                                            GUILayout.Space(fontSize * 1.5f);

                                            //if (gameObject != this.gameObject)
                                            {
                                                gameObject.SetActive(GUILayout.Toggle(gameObject.activeSelf, string.Empty));
                                            }
                                            /*
                                            else
                                            {
                                                GUILayout.Space(fontSize * 1.5f);
                                            }
                                            */

                                            Color oldColor = GUI.color;
                                            if (!gameObject.activeSelf)
                                            {
                                                GUI.color = Color.gray;
                                            }

                                            bool hasChildren = gameObject.transform.childCount > 0;
                                            if (hasChildren)
                                            {
                                                GUILayout.Label(BLACK_RIGHT_TRIANGLE);
                                            }
                                            else
                                            {
                                                GUILayout.Space(fontSize);
                                            }

                                            labelStyle.stretchWidth = true;
                                            GUILayout.Label(gameObject.name);
                                            labelStyle.stretchWidth = false;

                                            GUI.color = oldColor;

                                            buttonStyle.fixedWidth = treeButtonWidth;
                                            if (GUILayout.Button(WHITE_RIGHT_TRIANGLE))
                                            {
                                                buttonStyle.fixedWidth = 0;

                                                SelectGameObject(false);
                                                _oldGameObjectMaterialProperties.Clear();

                                                _currentGameObject = gameObject;

                                                SelectGameObject(true);

                                                _currentComponent = null;
                                                _showUntilRecursion = 0;
                                                _showClassIndex = 0;
                                                _showComponentHandlerExternalDetails = false;
                                                goto ResetStylesAndReturn;
                                            }
                                            buttonStyle.fixedWidth = 0;
                                        }
                                    }
                                }
                            }
                        }
                        else
                        {
                            //1C: CHOSEN SCENE, WITH A GAME OBJECT SELECTED, SHOW ALL CHILDREN
                            // AND POSSIBLY ALL PARENTS UNTIL SCENE
                            // ALSO SHOW INSPECTOR

                            //1C:HID: SHOW THREE PANELS, HIERARCHY, INSPECTOR, DETAILS
                            using (var horizontalScopeGameObject = new GUILayout.HorizontalScope("box"))
                            {
                                GUILayout.Space(horizontalPadding);

                                //1CH: HIERARCHY
                                using (var verticalScope = new GUILayout.VerticalScope("box"))
                                {
                                    Transform parentTransform = _currentGameObject.transform.parent;

                                    //1CHA: SHOW SCENE NAME
                                    using (var horizontalScope = new GUILayout.HorizontalScope("box"))
                                    {
                                        // SHOW SCENE AT TOP
                                        buttonStyle.fixedWidth = treeButtonWidth;
                                        if (GUILayout.Button(BLACK_LEFT_TRIANGLE))
                                        {
                                            buttonStyle.fixedWidth = 0;

                                            SelectGameObject(false);
                                            _oldGameObjectMaterialProperties.Clear();

                                            _currentGameObject = null;
                                            _currentComponent = null;
                                            _showUntilRecursion = 0;
                                            _showClassIndex = 0;
                                            _showComponentHandlerExternalDetails = false;
                                            goto ResetStylesAndReturn;
                                        }
                                        buttonStyle.fixedWidth = 0;

                                        FontStyle oldFontStyle = labelStyle.fontStyle;
                                        if (SceneManager.GetActiveScene() == _currentScene)
                                        {
                                            labelStyle.fontStyle = FontStyle.Bold;
                                        }

                                        string sceneName = SCENE_LEFT + _currentScene.name + SCENE_RIGHT;
                                        GUILayout.Label(sceneName);
                                        labelStyle.fontStyle = oldFontStyle;
                                    }

                                    Stack<Transform> allParents = new Stack<Transform>();
                                    //1CHB: SHOW PARENT
                                    if (parentTransform)
                                    {
                                        Transform ptPush = parentTransform;
                                        while (ptPush)
                                        {
                                            allParents.Push(ptPush);
                                            ptPush = ptPush.parent;
                                        }

                                        int indent = 0;
                                        foreach (Transform ptPop in allParents)
                                        {
                                            using (var horizontalScope = new GUILayout.HorizontalScope("box"))
                                            {
                                                GUILayout.Space(fontSize * 1.5f * (1 + indent++));
                                                // SHOW PARENT
                                                buttonStyle.fixedWidth = treeButtonWidth;
                                                if (GUILayout.Button(WHITE_LEFT_TRIANGLE))
                                                {
                                                    buttonStyle.fixedWidth = 0;

                                                    SelectGameObject(false);
                                                    _oldGameObjectMaterialProperties.Clear();

                                                    _currentGameObject = ptPop.gameObject;

                                                    SelectGameObject(true);

                                                    _currentComponent = null;
                                                    _showUntilRecursion = 0;
                                                    _showClassIndex = 0;
                                                    _showComponentHandlerExternalDetails = false;
                                                    goto ResetStylesAndReturn;
                                                }
                                                buttonStyle.fixedWidth = 0;

                                                Color oldColor = GUI.color;
                                                if (!ptPop.gameObject.activeInHierarchy)
                                                {
                                                    GUI.color = Color.gray;
                                                }

                                                GUILayout.Label(BLACK_DOWN_TRIANGLE);

                                                labelStyle.stretchWidth = true;
                                                GUILayout.Label(ptPop.gameObject.name);
                                                labelStyle.stretchWidth = false;

                                                GUI.color = oldColor;
                                            }
                                        }
                                    }

                                    //1CHC: SHOW GAME OBJECT
                                    using (var horizontalScope = new GUILayout.HorizontalScope("box"))
                                    {
                                        GUILayout.Space(fontSize * 1.5f * (1 + allParents.Count));

                                        if (_currentGameObject != this.gameObject)
                                        {
                                            _currentGameObject.SetActive(GUILayout.Toggle(_currentGameObject.activeSelf, string.Empty));
                                        }
                                        else
                                        {
                                            GUILayout.Space(fontSize * 1.5f);
                                        }

                                        Color oldColor = GUI.color;
                                        if (!_currentGameObject.activeInHierarchy)
                                        {
                                            GUI.color = Color.gray;
                                        }

                                        bool hasChildren = _currentGameObject.transform.childCount > 0;
                                        if (hasChildren)
                                        {
                                            GUILayout.Label(BLACK_DOWN_TRIANGLE);
                                        }
                                        else
                                        {
                                            GUILayout.Space(fontSize);
                                        }

                                        if (!_currentGameObject.activeInHierarchy)
                                        {
                                            GUI.color = CURRENT_GAME_OBJECT_INACTIVE_COLOR;
                                        }
                                        else
                                        {
                                            GUI.color = CURRENT_GAME_OBJECT_ACTIVE_COLOR;
                                        }

                                        FontStyle oldFontStyle = labelStyle.fontStyle;
                                        labelStyle.fontStyle = FontStyle.Bold;
                                        labelStyle.stretchWidth = true;
                                        GUILayout.Label(_currentGameObject.name);
                                        labelStyle.stretchWidth = false;
                                        labelStyle.fontStyle = oldFontStyle;

                                        GUI.color = oldColor;
                                    }

                                    if (_currentGameObject.transform.childCount > 0)
                                    {
                                        using (var verticalScopeChildren = new GUILayout.VerticalScope("box"))
                                        {
                                            //1CHD: SHOW CHILDREN
                                            for (int goIndex = 0; goIndex < _currentGameObject.transform.childCount; goIndex++)
                                            {
                                                GameObject gameObject = _currentGameObject.transform.GetChild(goIndex).gameObject;
                                                using (var horizontalScope = new GUILayout.HorizontalScope("box"))
                                                {
                                                    GUILayout.Space(fontSize * 1.5f * (2 + allParents.Count));

                                                    if (gameObject != this.gameObject)
                                                    {
                                                        gameObject.SetActive(GUILayout.Toggle(gameObject.activeSelf, string.Empty));
                                                    }
                                                    else
                                                    {
                                                        GUILayout.Space(fontSize * 1.5f);
                                                    }

                                                    Color oldColor = GUI.color;
                                                    if (!gameObject.activeInHierarchy)
                                                    {
                                                        GUI.color = Color.gray;
                                                    }

                                                    bool hasChildren = gameObject.transform.childCount > 0;
                                                    if (hasChildren)
                                                    {
                                                        GUILayout.Label(BLACK_RIGHT_TRIANGLE);
                                                    }
                                                    else
                                                    {
                                                        GUILayout.Space(fontSize);
                                                    }

                                                    labelStyle.stretchWidth = true;
                                                    GUILayout.Label(gameObject.name);
                                                    labelStyle.stretchWidth = false;

                                                    GUI.color = oldColor;

                                                    buttonStyle.fixedWidth = treeButtonWidth;
                                                    if (GUILayout.Button(WHITE_RIGHT_TRIANGLE))
                                                    {
                                                        buttonStyle.fixedWidth = 0;

                                                        SelectGameObject(false);
                                                        _oldGameObjectMaterialProperties.Clear();

                                                        _currentGameObject = gameObject;

                                                        SelectGameObject(true);

                                                        _currentComponent = null;
                                                        _showUntilRecursion = 0;
                                                        _showClassIndex = 0;
                                                        _showComponentHandlerExternalDetails = false;
                                                        goto ResetStylesAndReturn;
                                                    }
                                                    buttonStyle.fixedWidth = 0;
                                                }
                                            }
                                        }
                                    }
                                }

                                //COL 2: SHOW INSPECTOR
                                using (var verticalScope = new GUILayout.VerticalScope("box"))
                                {
                                    FontStyle oldFontStyle = labelStyle.fontStyle;
                                    labelStyle.fontStyle = FontStyle.Bold;
                                    GUILayout.Label("\u24D8 Inspector");
                                    labelStyle.fontStyle = oldFontStyle;

                                    //2CIB: COMPONENTS
                                    using (var componentsVerticalScope = new GUILayout.VerticalScope("box"))
                                    {
                                        for (int componentIndex = 0; componentIndex < _currentGameObject.GetComponentCount(); componentIndex++)
                                        {
                                            Component component = _currentGameObject.GetComponentAtIndex(componentIndex);
                                            if (component)
                                            {
                                                using (var horizontalScope = new GUILayout.HorizontalScope("box"))
                                                {
                                                    Behaviour behaviour = component as Behaviour;
                                                    Renderer renderer = component as Renderer;

                                                    bool componentEnabled = true;
                                                    if (behaviour)
                                                    {
                                                        if (behaviour != this)
                                                        {
                                                            behaviour.enabled = (GUILayout.Toggle(behaviour.enabled, string.Empty));
                                                        }
                                                        else
                                                        {
                                                            GUILayout.Space(fontSize * 1.5f);
                                                        }

                                                        if (!behaviour.enabled)
                                                        {
                                                            componentEnabled = false;
                                                        }
                                                    }
                                                    else if (renderer)
                                                    {
                                                        renderer.enabled = (GUILayout.Toggle(renderer.enabled, string.Empty));
                                                        if (!renderer.enabled)
                                                        {
                                                            componentEnabled = false;
                                                        }
                                                    }
                                                    else
                                                    {
                                                        GUILayout.Space(fontSize * 1.5f);
                                                    }

                                                    Color oldColor = GUI.color;
                                                    if (component == _currentComponent)
                                                    {
                                                        labelStyle.fontStyle = FontStyle.Bold;

                                                        if (!componentEnabled)
                                                        {
                                                            GUI.color = CURRENT_COMPONENT_DISABLED_COLOR;
                                                        }
                                                        else
                                                        {
                                                            GUI.color = CURRENT_COMPONENT_ENABLED_COLOR;
                                                        }
                                                    }
                                                    else if (!componentEnabled)
                                                    {
                                                        GUI.color = Color.gray;
                                                    }

                                                    labelStyle.stretchWidth = true;
                                                    GUILayout.Label(component.GetType().Name);
                                                    labelStyle.stretchWidth = false;
                                                    labelStyle.fontStyle = oldFontStyle;

                                                    GUI.color = oldColor;

                                                    if (component != this)
                                                    {
                                                        buttonStyle.fixedWidth = treeButtonWidth;
                                                        string buttonString = component == _currentComponent ? BLACK_RIGHT_TRIANGLE : WHITE_RIGHT_TRIANGLE;
                                                        if (GUILayout.Button(buttonString))
                                                        {
                                                            buttonStyle.fixedWidth = 0;

                                                            if (_currentComponent != component)
                                                            {
                                                                _currentComponent = component;
                                                            }
                                                            else
                                                            {
                                                                _currentComponent = null;
                                                                _showUntilRecursion = 0;
                                                                _showClassIndex = 0;
                                                                _showComponentHandlerExternalDetails = false;
                                                            }
                                                            goto ResetStylesAndReturn;
                                                        }
                                                        buttonStyle.fixedWidth = 0;
                                                    }
                                                }
                                            }
                                        }
                                    }
                                }
                                //COL 3: SHOW COMPONENT DETAILS
                                if (_currentComponent)
                                {
                                    using (var verticalScope = new GUILayout.VerticalScope("box"))
                                    {
                                        Type componentType = _currentComponent.GetType();

                                        using (var horizontalScope = new GUILayout.HorizontalScope("box"))
                                        {
                                            labelStyle = GUI.skin.label;

                                            Behaviour behaviour = _currentComponent as Behaviour;
                                            Renderer renderer = _currentComponent as Renderer;

                                            bool componentEnabled = true;
                                            if (behaviour)
                                            {
                                                behaviour.enabled = (GUILayout.Toggle(behaviour.enabled, string.Empty));
                                                if (!behaviour.enabled)
                                                {
                                                    componentEnabled = false;
                                                }
                                            }
                                            else if (renderer)
                                            {
                                                renderer.enabled = (GUILayout.Toggle(renderer.enabled, string.Empty));
                                                if (!renderer.enabled)
                                                {
                                                    componentEnabled = false;
                                                }
                                            }
                                            else
                                            {
                                                GUILayout.Space(labelStyle.fontSize * 1.5f);
                                            }

                                            Color oldColor = GUI.color;
                                            if (!componentEnabled)
                                            {
                                                GUI.color = CURRENT_COMPONENT_DISABLED_COLOR;
                                            }
                                            else
                                            {
                                                GUI.color = CURRENT_COMPONENT_ENABLED_COLOR;
                                            }

                                            FontStyle oldFontStyle = labelStyle.fontStyle;
                                            labelStyle.fontStyle = FontStyle.Bold;
                                            labelStyle.stretchWidth = true;
                                            GUILayout.Label(componentType.Name);
                                            labelStyle.stretchWidth = false;
                                            labelStyle.fontStyle = oldFontStyle;

                                            GUI.color = oldColor;
                                        }

                                        int recursionLevel = 0;

                                        ShowPropertiesAndFieldsForType(componentType, _currentComponent, recursionLevel);
                                        ExecuteComponentHandlersForType(componentType, _currentComponent);
                                    }
                                }
                            }
                        }
                    }
                }
            }

        ShowFooterAndReturn:
            using (var horizontalScope = new GUILayout.HorizontalScope("box"))
            {
                GUILayout.Space(horizontalPadding);
                if (!_showFPS)
                {
                    if (!_minimize)
                    {
                        int oldFontSize = labelStyle.fontSize;
                        labelStyle.fontSize = fontSize / 2;
                        bool oldStretchWidth = labelStyle.stretchWidth;
                        labelStyle.stretchWidth = true;
                        GUILayout.Label("Device Hierarchy IMGUI v1.2.7 \u00A9 2026 Anexas, All Rights Reserved.");
                        labelStyle.stretchWidth = oldStretchWidth;
                        labelStyle.fontSize = oldFontSize;
                    }

                    GUILayout.Label("FPS");
                }

                float oldFixedWidth = buttonStyle.fixedWidth;
                float oldFixedHeight = buttonStyle.fixedHeight;
                buttonStyle.fixedWidth = buttonStyle.fontSize;
                buttonStyle.fixedHeight = buttonStyle.fontSize;
                string buttonString = _showFPS ? LEFT_HEADED_ARROW : RIGHT_HEADED_ARROW;
                if (GUILayout.Button(buttonString))
                {
                    _showFPS = !_showFPS;
                    if (!_showFPS)
                    {
                        QualitySettings.vSyncCount = _originalVSync;
                        Application.targetFrameRate = _originalTargetFrameRate;
                    }
                }

                if (_showFPS)
                {
                    Color oldColor = GUI.color;

                    int oldPaddingLeft = labelStyle.padding.left;
                    int oldPaddingRight = labelStyle.padding.right;

                    labelStyle.padding.right = 0;
                    labelStyle.padding.left = 0;

                    bool extraPanels = _minimize && _minFPSVertical;
                    if (extraPanels)
                    {
                        GUILayout.BeginVertical();
                        GUILayout.BeginHorizontal();
                    }

                    if (FrameTimingManager.IsFeatureEnabled())
                    {
                        {
                            GUILayout.Label("FPS:");
                            GUI.color = _fpsCounter._fpsFrameTimeColor;
                            GUILayout.Label(string.Format("{0,5:0.0}", _fpsCounter._fpsFrameTime));
                            GUI.color = oldColor;
                        }

                        if (extraPanels)
                        {
                            GUILayout.EndHorizontal();
                            GUILayout.BeginHorizontal();
                            GUILayout.Label("CPU:");
                        }
                        else
                        {
                            GUILayout.Label(" CPU:");
                        }

                        {
                            GUI.color = _fpsCounter._cpuFrameTimeColor;
                            GUILayout.Label(string.Format("{0,5:0.0}", _fpsCounter._cpuFrameTime));
                            GUI.color = oldColor;
                        }

                        if (extraPanels)
                        {
                            GUILayout.Label("ms");
                            GUILayout.EndHorizontal();
                            GUILayout.BeginHorizontal();
                            GUILayout.Label("GPU:");
                        }
                        else
                        {
                            GUILayout.Label("ms GPU:");
                        }

                        {
                            GUI.color = _fpsCounter._gpuFrameTimeColor;
                            GUILayout.Label(string.Format("{0,5:0.0}", _fpsCounter._gpuFrameTime));
                            GUI.color = oldColor;
                        }
                    }
                    else
                    {
                        Color fpsColor = _fpsCounter._FPSColor;

                        {
                            GUILayout.Label("FPS:");
                            GUI.color = fpsColor;
                            GUILayout.Label(string.Format("{0,5:0.0}", _fpsCounter._FPS));
                            GUI.color = oldColor;
                        }

                        if (extraPanels)
                        {
                            GUILayout.EndHorizontal();
                            GUILayout.BeginHorizontal();
                            GUILayout.Label("CPU:");
                        }
                        else
                        {
                            GUILayout.Label(" CPU:");
                        }

                        {
                            GUI.color = fpsColor;
                            GUILayout.Label(string.Format("{0,5:0.0}", 1000.0f / _fpsCounter._FPS));
                            GUI.color = oldColor;
                        }
                    }

                    if (extraPanels)
                    {
                        GUILayout.Label("ms");
                        GUILayout.EndHorizontal();
                        GUILayout.BeginHorizontal();
                    }
                    else
                    {
                        GUILayout.Label("ms ");
                    }

                    {
                        bool vSyncEnabled = GUILayout.Toggle(QualitySettings.vSyncCount > 0, string.Empty);
                        if (vSyncEnabled)
                        {
                            if (_originalVSync > 0)
                            {
                                QualitySettings.vSyncCount = _originalVSync;
                            }
                            else
                            {
                                QualitySettings.vSyncCount = 1;
                            }

                            Application.targetFrameRate = _originalTargetFrameRate;
                        }
                        else
                        {
                            QualitySettings.vSyncCount = 0;
                            Application.targetFrameRate = 1000;
                        }

                        if (QualitySettings.vSyncCount == 0)
                        {
                            GUI.color = Color.gray;
                        }
                        GUILayout.Label("VSync");
                        GUI.color = oldColor;

                        if (extraPanels)
                        {
                            bool oldStretchWidth = labelStyle.stretchWidth;
                            labelStyle.stretchWidth = true;
                            GUILayout.Label(" ");
                            labelStyle.stretchWidth = oldStretchWidth;
                        }

                        if (_minimize)
                        {
                            buttonString = _minFPSVertical ? NORTH_EAST_ARROW : SOUTH_WEST_ARROW;
                            if (GUILayout.Button(buttonString))
                            {
                                _minFPSVertical = !_minFPSVertical;
                            }
                        }
                    }

                    if (extraPanels)
                    {
                        GUILayout.EndHorizontal();
                        GUILayout.EndVertical();
                    }

                    labelStyle.padding.right = oldPaddingRight;
                    labelStyle.padding.left = oldPaddingLeft;
                }
                buttonStyle.fixedWidth = oldFixedWidth;
                buttonStyle.fixedHeight = oldFixedHeight;
            }

        ResetStylesAndReturn:
            GUI.skin.label = labelStyle_Backup;
            GUI.skin.button = buttonStyle_Backup;
            GUI.skin.toggle = toggleStyle_Backup;
            GUI.skin.textField = textFieldStyle_Backup;
            GUI.skin.horizontalScrollbar = horizontalScrollbarStyle_Backup;
            GUI.skin.horizontalScrollbarThumb = horizontalScrollbarThumbStyle_Backup;
            GUI.skin.verticalScrollbar = verticalScrollbarStyle_Backup;
            GUI.skin.verticalScrollbarThumb = verticalScrollbarThumbStyle_Backup;
        }

        Color GetFPSColor(float fpsValue)
        {
            if (fpsValue >= 500.0f)
            {
                return Color.magenta;
            }
            else if (fpsValue >= 200.0f)
            {
                return Color.Lerp(color_blueViolet, Color.magenta, (fpsValue - 200.0f)/300.0f);
            }
            else if (fpsValue >= 100.0f)
            {
                return Color.Lerp(Color.cyan, color_blueViolet, (fpsValue - 100.0f)/100.0f);
            }
            else if (fpsValue >= 60.0f)
            {
                return Color.Lerp(Color.green, Color.cyan, (fpsValue - 60.0f)/40.0f);
            }
            else if (fpsValue >= 30.0f)
            {
                return Color.Lerp(Color.yellow, Color.green, (fpsValue - 30.0f)/30.0f);
            }
            else if (fpsValue >= 20.0f)
            {
                return Color.Lerp(color_orange, Color.yellow, (fpsValue - 20.0f)/10.0f);
            }
            else if (fpsValue >= 15.0f)
            {
                return Color.Lerp(color_orangeRed, color_orange, (fpsValue - 10.0f)/5.0f);
            }
            else if (fpsValue >= 10.0f)
            {
                return Color.Lerp(Color.red, color_orangeRed, (fpsValue - 10.0f)/5.0f);
            }
            else
            {
                return Color.red;
            }
        }

        static private string LEFT_HEADED_ARROW = "\u2190"; // "\u2B60";
        static private string RIGHT_HEADED_ARROW = "\u2192"; // "\u2B62";
        static private string NORTH_EAST_ARROW = "\u2197";
        static private string SOUTH_WEST_ARROW = "\u2199";

        private class FPSCounter
        {
            public const float MEASURE_TIME = 1.0f;
            public float _nextCheckTime = 0.0f;
            public int _frameCount = 0;
            public float _FPS = 0.0f;
            public Color _FPSColor = Color.white;
            public float _fpsFrameTime = 0.0f;
            public Color _fpsFrameTimeColor = Color.white;
            public float _cpuFrameTime = 0.0f;
            public Color _cpuFrameTimeColor = Color.white;
            public float _gpuFrameTime = 0.0f;
            public Color _gpuFrameTimeColor = Color.white;
        }

        private bool _showFPS = false;
        private FPSCounter _fpsCounter = new FPSCounter();
        private FrameTiming[] _FrameTimings = new FrameTiming[1];

        private int _originalVSync = 1;
        private int _originalTargetFrameRate = 30;

        protected void Update()
        {
            if (_show && _showFPS)
            {
                _fpsCounter._frameCount++;
                if (Time.realtimeSinceStartup > _fpsCounter._nextCheckTime)
                {
                    if (FrameTimingManager.IsFeatureEnabled())
                    {
                        FrameTimingManager.CaptureFrameTimings();
                        var ret = FrameTimingManager.GetLatestTimings((uint)_FrameTimings.Length, _FrameTimings);
                        if (ret > 0)
                        {
                            float largerFrameTime = (float) ((_FrameTimings[0].cpuFrameTime > _FrameTimings[0].gpuFrameTime)
                                ? _FrameTimings[0].cpuFrameTime
                                : _FrameTimings[0].gpuFrameTime);
                            if (largerFrameTime > 0.0f)
                            {
                                _fpsCounter._fpsFrameTime = (float) (1000.0f / largerFrameTime);
                                _fpsCounter._fpsFrameTimeColor = GetFPSColor(_fpsCounter._fpsFrameTime);
                            }
                            else
                            {
                                _fpsCounter._fpsFrameTimeColor = Color.white;
                            }

                            _fpsCounter._cpuFrameTime = (float) _FrameTimings[0].cpuFrameTime;
                            if (_fpsCounter._cpuFrameTime > 0.0f)
                            {
                                _fpsCounter._cpuFrameTimeColor = GetFPSColor(1000.0f / _fpsCounter._cpuFrameTime);
                            }
                            else
                            {
                                _fpsCounter._cpuFrameTimeColor = Color.white;
                            }

                            _fpsCounter._gpuFrameTime = (float) _FrameTimings[0].gpuFrameTime;
                            if (_fpsCounter._gpuFrameTime > 0.0f)
                            {
                                _fpsCounter._gpuFrameTimeColor = GetFPSColor(1000.0f / _fpsCounter._gpuFrameTime);
                            }
                            else
                            {
                                _fpsCounter._gpuFrameTimeColor = Color.white;
                            }
                        }
                    }

                    _fpsCounter._FPS = (float)(_fpsCounter._frameCount / FPSCounter.MEASURE_TIME);
                    _fpsCounter._FPSColor = GetFPSColor(_fpsCounter._FPS);
                    _fpsCounter._frameCount = 0;
                    _fpsCounter._nextCheckTime = Time.realtimeSinceStartup + FPSCounter.MEASURE_TIME;
                }
            }
        }

        private int _showClassIndex = 0;
        private int _showVolumeComponentIndex = 0;
        private int _showParticleSystemModuleIndex = 0;

        private static Dictionary<Type, int> _particleSystemModulesDictionary = new Dictionary<Type, int>();
        private static int ParticleSystemModulesCount
        {
            get
            {
                if (_particleSystemModulesDictionary.Count == 0)
                {
                    Type currentType = typeof(ParticleSystem);
                    int index = 0;
                    PropertyInfo[] propertyInfosPublic = currentType.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly);
                    foreach (var propertyInfo in propertyInfosPublic)
                    {
                        if (!propertyInfo.IsDefined(typeof(ObsoleteAttribute))
                            && (propertyInfo.CanWrite
                                || (propertyInfo.PropertyType.IsValueType
                                    && !propertyInfo.PropertyType.IsPrimitive)))
                        {
                            if (IsTypeParticleSystemModule(propertyInfo.PropertyType))
                            {
                                _particleSystemModulesDictionary.Add(propertyInfo.PropertyType, index++);
                            }
                        }
                    }
                }

                return _particleSystemModulesDictionary.Count;
            }
        }

        static bool IsTypeParticleSystemModule(Type type)
        {
            return type.FullName.StartsWith("UnityEngine.ParticleSystem+")
                                    && type.FullName.EndsWith("Module");
        }

        private void ShowPropertiesAndFieldsForType(Type type, object obj, int recursionLevel)
        {
            recursionLevel++;
            Stack<Type> allBases = new Stack<Type>();
            allBases.Push(type);
            Type basePush = type.BaseType;
            while (basePush != null && basePush != typeof(System.Object) && basePush != typeof(System.ValueType))
            {
                allBases.Push(basePush);
                basePush = basePush.BaseType;
            }

            if (recursionLevel == 1 && _showClassIndex > allBases.Count)
            {
                _showClassIndex = allBases.Count;
            }

            using (var verticalScope = new GUILayout.VerticalScope("box"))
            {
                GUIStyle labelStyle = GUI.skin.label;

                if (recursionLevel > 1 && !(type.IsSubclassOf(typeof(VolumeComponent))) && !IsTypeParticleSystemModule(type))
                {
                    Color oldTypeColor = GUI.color;
                    FontStyle oldTypeFontStyle = labelStyle.fontStyle;
                    GUI.skin.label.fontStyle = FontStyle.Bold;
                    GUI.color = Color.yellow;
                    GUILayout.Label(type.Name);
                    labelStyle.fontStyle = oldTypeFontStyle;
                    GUI.color = oldTypeColor;
                }

                for (int i = 0; i < allBases.Count; i++)
                {
                    Type currentType = allBases.ElementAt(i);

                    bool showDetails = _showClassIndex == i+1;
                    if (recursionLevel == 1)
                    {
                        using (var horizontalScope = new GUILayout.HorizontalScope("box"))
                        {
                            float oldFixedWidth = GUI.skin.button.fixedWidth;
                            GUI.skin.button.fixedWidth = GUI.skin.button.fontSize * 1.5f;
                            string buttonString = (showDetails ? BLACK_DOWN_TRIANGLE : BLACK_RIGHT_TRIANGLE);
                            if (GUILayout.Button(buttonString))
                            {
                                if (showDetails)
                                {
                                    _showClassIndex = 0;
                                    showDetails = false;
                                }
                                else
                                {
                                    _showClassIndex = i + 1;
                                    showDetails = true;
                                    _showComponentHandlerExternalDetails = false;
                                }
                            }
                            GUI.skin.button.fixedWidth = oldFixedWidth;

                            Color oldColor = GUI.color;

                            if (currentType == _currentComponent.GetType())
                            {
                                GUI.color = CURRENT_COMPONENT_ENABLED_COLOR;
                            }

                            FontStyle oldFontStyle = labelStyle.fontStyle;
                            if (showDetails)
                            {
                                labelStyle.fontStyle = FontStyle.Bold;
                            }

                            //GUILayout.Label(currentType.FullName);
                            GUILayout.Label("{" + currentType.Name + "}");
                            labelStyle.fontStyle = oldFontStyle;

                            GUI.color = oldColor;
                        }
                    }

                    if (showDetails || recursionLevel != 1)
                    {
                        if (currentType == typeof(ParticleSystem))
                        {
                            if (_showParticleSystemModuleIndex > ParticleSystemModulesCount)
                            {
                                _showParticleSystemModuleIndex = ParticleSystemModulesCount;
                            }

                            PropertyInfo[] propertyInfosPublic = currentType.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly);
                            foreach (var propertyInfo in propertyInfosPublic)
                            {
                                if (!propertyInfo.IsDefined(typeof(ObsoleteAttribute))
                                    && (propertyInfo.CanWrite
                                        || (propertyInfo.PropertyType.IsValueType
                                            && !propertyInfo.PropertyType.IsPrimitive)))
                                {
                                    int psmi = _particleSystemModulesDictionary.ContainsKey(propertyInfo.PropertyType) ? _particleSystemModulesDictionary[propertyInfo.PropertyType] : -1;
                                    if (psmi > -1)
                                    {
                                        object value = propertyInfo.GetValue(obj);
                                        if (value != null)
                                        {
                                            Color oldGUIColor = GUI.color;

                                            using (var horizontalScopeModule = new GUILayout.HorizontalScope("box"))
                                            {
                                                GUILayout.Space(GUI.skin.label.fontSize * 1.5f);

                                                PropertyInfo enabledPropertyInfo = propertyInfo.PropertyType.GetProperty("enabled");
                                                if (enabledPropertyInfo != null)
                                                {
                                                    bool oldEnabled = (bool)enabledPropertyInfo.GetValue(value);
                                                    bool newEnabled = GUILayout.Toggle(oldEnabled, string.Empty);
                                                    if (newEnabled != oldEnabled)
                                                    {
                                                        enabledPropertyInfo.SetValue(value, newEnabled);
                                                    }

                                                    if (!newEnabled)
                                                    {
                                                        GUI.color = Color.gray;
                                                    }
                                                }
                                                else
                                                {
                                                    GUILayout.Space(GUI.skin.label.fontSize * 1.5f);
                                                }

                                                float oldFixedWidth = GUI.skin.button.fixedWidth;
                                                GUI.skin.button.fixedWidth = GUI.skin.button.fontSize * 1.5f;
                                                string particleSystemModuleButtonString = (_showParticleSystemModuleIndex == (psmi + 1) ? BLACK_DOWN_TRIANGLE : BLACK_RIGHT_TRIANGLE);
                                                if (GUILayout.Button(particleSystemModuleButtonString))
                                                {
                                                    if (_showParticleSystemModuleIndex == (psmi + 1))
                                                    {
                                                        _showParticleSystemModuleIndex = 0;
                                                    }
                                                    else
                                                    {
                                                        _showParticleSystemModuleIndex = psmi + 1;
                                                    }
                                                }
                                                GUI.skin.button.fixedWidth = oldFixedWidth;

                                                Color oldGUIOldPSMHeadingColor = GUI.color;
                                                FontStyle oldGUIOldPSMHeadingFontStyle = GUI.skin.label.fontStyle;
                                                if (_showParticleSystemModuleIndex == (psmi + 1))
                                                {
                                                    GUI.color *= Color.yellow;
                                                    GUI.skin.label.fontStyle = FontStyle.Bold;
                                                }
                                                GUILayout.Label(propertyInfo.PropertyType.Name);
                                                GUI.skin.label.fontStyle = oldGUIOldPSMHeadingFontStyle;
                                                GUI.color = oldGUIOldPSMHeadingColor;
                                            }

                                            // do type check and call this again
                                            if (_showParticleSystemModuleIndex == (psmi + 1))
                                            {
                                                using (var horizontalScope = new GUILayout.HorizontalScope("box"))
                                                {
                                                    GUILayout.Space(GUI.skin.label.fontSize * 2);
                                                    ShowPropertiesAndFieldsForType(propertyInfo.PropertyType, value, recursionLevel);
                                                }
                                            }

                                            GUI.color = oldGUIColor;
                                        }
                                    }
                                    else
                                    {
                                        HandleMemberInfo(propertyInfo, obj, recursionLevel);
                                    }
                                }
                            }
                        }
                        else
                        {
                            PropertyInfo[] propertyInfosPublic = currentType.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly);
                            foreach (var propertyInfo in propertyInfosPublic)
                            {
                                if (!propertyInfo.IsDefined(typeof(ObsoleteAttribute))
                                    && (propertyInfo.CanWrite
                                        || (propertyInfo.PropertyType.IsValueType
                                            && !propertyInfo.PropertyType.IsPrimitive)))
                                {
                                    HandleMemberInfo(propertyInfo, obj, recursionLevel);
                                }
                            }
                        }

                        FieldInfo[] fieldInfosPublic = currentType.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly);
                        foreach (var fieldInfo in fieldInfosPublic)
                        {
                            HandleMemberInfo(fieldInfo, obj, recursionLevel);
                        }

                        FieldInfo[] fieldInfosPrivate = currentType.GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);//  | BindingFlags.DeclaredOnly
                        foreach (var fieldInfo in fieldInfosPrivate)
                        {
                            if (fieldInfo.IsDefined(typeof(SerializeField)))
                            {
                                HandleMemberInfo(fieldInfo, obj, recursionLevel);
                            }
                        }
                    }
                }
            }
        }

        private int _showUntilRecursion = 0;
        private int _arrayIndex = 0;

        private void HandleMemberInfo(MemberInfo memberInfo, object obj, int recursionLevel)
        {
            PropertyInfo propertyInfo = memberInfo as PropertyInfo;
            FieldInfo fieldInfo = memberInfo as FieldInfo;
            TypeInfo typeInfo = memberInfo as TypeInfo;

            bool isProperty = (memberInfo.MemberType == MemberTypes.Property);
            bool isField = (memberInfo.MemberType == MemberTypes.Field);
            bool isType = (memberInfo.MemberType == MemberTypes.TypeInfo);
            Type memberType = isProperty ? propertyInfo.PropertyType : (isField ? fieldInfo.FieldType : typeInfo.AsType());
            //bool isWriteable = isProperty ? propertyInfo.CanWrite : isField;

            object value = null;

            if (obj != null)
            {
                try
                {
                    if (isProperty)
                    {
                        ParameterInfo[] indexedParameters = propertyInfo.GetIndexParameters();

                        if (!indexedParameters.Any())
                        {
                            value = propertyInfo.GetValue(obj);
                        }
                    }
                    else if (isField)
                    {
                        value = fieldInfo.GetValue(obj);
                    }
                    else
                    {
                        value = obj;
                    }
                }
                catch (TargetParameterCountException tpc)
                {
                    Debug.LogError(tpc.Message + "\nTPC on accessing " + memberInfo.MemberType + ": " + memberInfo.Name + " on obj: " + obj);
                }
                catch (TargetInvocationException tie)
                {
                    Debug.LogError(tie.Message + "\nTIE on accessing " + memberInfo.MemberType + ": " + memberInfo.Name + " on obj: " + obj);
                }
                catch (NullReferenceException nre)
                {
                    Debug.LogError(nre.Message + "\nNRE on accessing " + memberInfo.MemberType + ": " + memberInfo.Name + " on obj: " + obj);
                }
                catch (Exception e)
                {
                    Debug.LogError(e.Message + "\nE on accessing " + memberInfo.MemberType + ": " + memberInfo.Name + " on obj: " + obj);
                }
            }

            Action<object, object> SetValue = (object o1, object o2) => { };
            if (isProperty && propertyInfo.CanWrite)
            {
                SetValue = propertyInfo.SetValue;
            }
            else if (isField)
            {
                SetValue = fieldInfo.SetValue;
            }

            using (var horizontalScope = new GUILayout.HorizontalScope("box"))
            {
                GUILayout.Space(GUI.skin.label.fontSize * 1.5f);

                if (!isType)
                {
                    bool oldLabelStyleStretchWidth = GUI.skin.label.stretchWidth;
                    GUI.skin.label.stretchWidth = true;
                    GUILayout.Label(memberInfo.Name);
                    GUI.skin.label.stretchWidth = oldLabelStyleStretchWidth;
                }

                if (value != null)
                {
                    float oldTextFieldFixedWidth = GUI.skin.textField.fixedWidth;
                    GUI.skin.textField.fixedWidth = 5 * GUI.skin.textField.fontSize;

                    if (memberType == typeof(bool))
                    {
                        bool oldVal = (bool)value;
                        bool newVal = GUILayout.Toggle(oldVal, string.Empty);
                        if (newVal != oldVal)
                        {
                            SetValue(obj, newVal);
                        }
                    }
                    else if (memberType == typeof(string))
                    {
                        string oldStr = (string)value;
                        string newStr = GUILayout.TextField(oldStr);
                        if (!oldStr.Equals(newStr))
                        {
                            SetValue(obj, newStr);
                        }
                    }
                    else if (memberType.IsEnum)
                    {
                        GUILayout.Label(memberType.Name + ".");
                        object enumOldObject = value;
                        string enumOldString = enumOldObject.ToString();
                        string enumNewString = GUILayout.TextField(enumOldString);
                        if (!enumOldString.Equals(enumNewString))
                        {
                            object enumValue;
                            bool isEnum = Enum.TryParse(memberType, enumNewString, out enumValue);
                            if (isEnum)
                            {
                                SetValue(obj, enumValue);
                            }
                        }
                    }
                    else if (memberType == typeof(int))
                    {
                        int oldNum = (int)value;
                        string numString = GUILayout.TextField(value.ToString());
                        int newNum = 0;
                        bool isNum = int.TryParse(numString, out newNum);
                        if (isNum && newNum != oldNum)
                        {
                            SetValue(obj, newNum);
                        }
                    }
                    else if (memberType == typeof(float))
                    {
                        float oldNum = (float)value;
                        string numString = GUILayout.TextField(value.ToString());

                        float newNum = 0;
                        bool isNum = float.TryParse(numString, out newNum);
                        if (isNum && newNum != oldNum)
                        {
                            SetValue(obj, newNum);
                        }
                    }
                    else if (memberType == typeof(Vector2))
                    {
                        Vector2 vector2 = (Vector2)value;

                        GUILayout.Label("x: ");
                        string numString = GUILayout.TextField(vector2.x.ToString());
                        float numX = 0;
                        bool isNumX = float.TryParse(numString, out numX);

                        GUILayout.Label("y: ");
                        numString = GUILayout.TextField(vector2.y.ToString());
                        float numY = 0;
                        bool isNumY = float.TryParse(numString, out numY);

                        if (isNumX && isNumY)
                        {
                            Vector2 newVector2 = new Vector2(numX, numY);
                            if (newVector2 != vector2)
                            {
                                SetValue(obj, newVector2);
                            }
                        }
                    }
                    else if (memberType == typeof(Vector3))
                    {
                        Vector3 vector3 = (Vector3)value;

                        GUILayout.Label("x: ");
                        string numString = GUILayout.TextField(vector3.x.ToString());
                        float numX = 0;
                        bool isNumX = float.TryParse(numString, out numX);

                        GUILayout.Label("y: ");
                        numString = GUILayout.TextField(vector3.y.ToString());
                        float numY = 0;
                        bool isNumY = float.TryParse(numString, out numY);

                        GUILayout.Label("z: ");
                        numString = GUILayout.TextField(vector3.z.ToString());
                        float numZ = 0;
                        bool isNumZ = float.TryParse(numString, out numZ);

                        if (isNumX && isNumY && isNumZ)
                        {
                            Vector3 newVector3 = new Vector3(numX, numY, numZ);
                            if (newVector3 != vector3)
                            {
                                SetValue(obj, newVector3);
                            }
                        }
                    }
                    else if (memberType == typeof(Vector4))
                    {
                        Vector4 vector4 = (Vector4)value;

                        GUILayout.Label("x: ");
                        string numString = GUILayout.TextField(vector4.x.ToString());
                        float numX = 0;
                        bool isNumX = float.TryParse(numString, out numX);

                        GUILayout.Label("y: ");
                        numString = GUILayout.TextField(vector4.y.ToString());
                        float numY = 0;
                        bool isNumY = float.TryParse(numString, out numY);

                        GUILayout.Label("z: ");
                        numString = GUILayout.TextField(vector4.z.ToString());
                        float numZ = 0;
                        bool isNumZ = float.TryParse(numString, out numZ);

                        GUILayout.Label("w: ");
                        numString = GUILayout.TextField(vector4.w.ToString());
                        float numW = 0;
                        bool isNumW = float.TryParse(numString, out numW);

                        if (isNumX && isNumY && isNumZ && isNumW)
                        {
                            Vector4 newVector4 = new Vector4(numX, numY, numZ, numW);
                            if (newVector4 != vector4)
                            {
                                SetValue(obj, newVector4);
                            }
                        }
                    }
                    else if (memberType == typeof(Quaternion))
                    {
                        Quaternion quaternion = (Quaternion)value;

                        GUILayout.Label("x: ");
                        string numString = GUILayout.TextField(quaternion.x.ToString());
                        float numX = 0;
                        bool isNumX = float.TryParse(numString, out numX);

                        GUILayout.Label("y: ");
                        numString = GUILayout.TextField(quaternion.y.ToString());
                        float numY = 0;
                        bool isNumY = float.TryParse(numString, out numY);

                        GUILayout.Label("z: ");
                        numString = GUILayout.TextField(quaternion.z.ToString());
                        float numZ = 0;
                        bool isNumZ = float.TryParse(numString, out numZ);

                        GUILayout.Label("w: ");
                        numString = GUILayout.TextField(quaternion.w.ToString());
                        float numW = 0;
                        bool isNumW = float.TryParse(numString, out numW);

                        if (isNumX && isNumY && isNumZ && isNumW)
                        {
                            Quaternion newQuaternion = new Quaternion(numX, numY, numZ, numW);
                            if (newQuaternion != quaternion)
                            {
                                SetValue(obj, newQuaternion);
                            }
                        }
                    }
                    else if (memberType == typeof(Color))
                    {
                        Color color = (Color)value;

                        GUILayout.Label("r: ");
                        string numString = GUILayout.TextField(color.r.ToString());
                        float numR = 0;
                        bool isNumR = float.TryParse(numString, out numR);

                        GUILayout.Label("g: ");
                        numString = GUILayout.TextField(color.g.ToString());
                        float numG = 0;
                        bool isNumG = float.TryParse(numString, out numG);

                        GUILayout.Label("b: ");
                        numString = GUILayout.TextField(color.b.ToString());
                        float numB = 0;
                        bool isNumB = float.TryParse(numString, out numB);

                        GUILayout.Label("a: ");
                        numString = GUILayout.TextField(color.a.ToString());
                        float numA = 0;
                        bool isNumA = float.TryParse(numString, out numA);

                        if (isNumR && isNumG && isNumB && isNumA)
                        {
                            Color newColor = new Color(numR, numG, numB, numA);
                            if (newColor != color)
                            {
                                SetValue(obj, newColor);
                            }
                        }
                    }
                    else if (memberType == typeof(Texture))
                    {
                        Texture texture = (Texture)value;

                        if (texture != null)
                        {
                            GUILayout.Label(texture);
                        }
                    }
                    else if (memberType.Name == "PhysicsMaterial") // not available in Unity 2022
                    {
                        GUILayout.Label(value.ToString());
                    }
                    else if (memberType != null && !memberType.IsPrimitive && !value.ToString().Equals("null"))
                    {
                        Color oldGUIColor = GUI.color;
                        PropertyInfo enabledPropertyInfo = memberType.GetProperty("enabled");
                        if (enabledPropertyInfo != null)
                        {
                            bool oldEnabled = (bool)enabledPropertyInfo.GetValue(value);
                            bool newEnabled = GUILayout.Toggle(oldEnabled, string.Empty);
                            if (newEnabled != oldEnabled)
                            {
                                enabledPropertyInfo.SetValue(value, newEnabled);
                            }

                            if (!newEnabled)
                            {
                                GUI.color = Color.gray;
                            }
                        }

                        if (memberType.IsSubclassOf(typeof(VolumeParameter)))
                        {
                            VolumeParameter volumeParameter = (VolumeParameter)value;

                            bool oldOverrideState = volumeParameter.overrideState;
                            bool newOverrideState = (GUILayout.Toggle(oldOverrideState, string.Empty));

                            if (newOverrideState != oldOverrideState)
                            {
                                volumeParameter.overrideState = newOverrideState;
                            }

                            if (!newOverrideState)
                            {
                                GUI.color = Color.gray;
                            }
                        }

                        bool showDetails = _showUntilRecursion >= recursionLevel;
                        float oldButtonFixedWidth = GUI.skin.button.fixedWidth;
                        GUI.skin.button.fixedWidth = GUI.skin.button.fontSize * 2;
                        string buttonString = recursionLevel.ToString() + ":" + (showDetails ? BLACK_DOWN_TRIANGLE : BLACK_RIGHT_TRIANGLE);
                        if (GUILayout.Button(buttonString))
                        {
                            if (showDetails)
                            {
                                _showUntilRecursion = recursionLevel - 1;
                                showDetails = false;
                            }
                            else
                            {
                                _showUntilRecursion = recursionLevel;
                                showDetails = true;
                            }
                        }
                        GUI.skin.button.fixedWidth = oldButtonFixedWidth;

                        if (showDetails)
                        {
                            if (memberType.IsSubclassOf(typeof(Array)))
                            {
                                Array array = (Array)value;

                                if (array != null && array.Length > 0)
                                {
                                    GUILayout.Label("[");
                                    string numString = GUILayout.TextField(_arrayIndex.ToString());
                                    string length = (array.Length - 1).ToString();
                                    GUILayout.Label("/" + length + "]");

                                    bool oldLabelStyleStretchWidth = GUI.skin.label.stretchWidth;
                                    GUI.skin.label.stretchWidth = true;
                                    GUILayout.Label("");
                                    GUI.skin.label.stretchWidth = oldLabelStyleStretchWidth;

                                    int newNum = 0;
                                    bool isNum = int.TryParse(numString, out newNum);

                                    if (isNum && newNum != _arrayIndex)
                                    {
                                        if (newNum < 0)
                                        {
                                            newNum = 0;
                                        }

                                        if (newNum >= array.Length)
                                        {
                                            newNum = array.Length - 1;
                                        }
                                        _arrayIndex = newNum;
                                    }

                                    object elem = array.GetValue(_arrayIndex);
                                    HandleMemberInfo(elem.GetType(), elem, recursionLevel);
                                }
                                else
                                {
                                    bool oldLabelStyleStretchWidth = GUI.skin.label.stretchWidth;
                                    GUI.skin.label.stretchWidth = true;
                                    GUILayout.Label("[Empty]");
                                    GUI.skin.label.stretchWidth = oldLabelStyleStretchWidth;
                                }
                            }
                            else if (memberType == typeof(VolumeProfile))
                            {
                                VolumeProfile volumeProfile = (VolumeProfile)value;
                                if (volumeProfile != null)
                                {
                                    using (var verticalScopeVolumeProfile = new GUILayout.VerticalScope("box"))
                                    {
                                        Color oldVolumeProfileNameColor = GUI.color;
                                        FontStyle oldVolumeProfileNameFontStyle = GUI.skin.label.fontStyle;
                                        GUI.skin.label.fontStyle = FontStyle.Bold;
                                        GUI.color = Color.yellow;
                                        GUILayout.Label(volumeProfile.name);
                                        GUI.skin.label.fontStyle = oldVolumeProfileNameFontStyle;
                                        GUI.color = oldVolumeProfileNameColor;

                                        if (_showVolumeComponentIndex > volumeProfile.components.Count)
                                        {
                                            _showVolumeComponentIndex = volumeProfile.components.Count;
                                        }

                                        // show every component separate
                                        for (int i = 0; i < volumeProfile.components.Count; i++)
                                        {
                                            VolumeComponent volumeComponent = volumeProfile.components.ElementAt(i);

                                            using (var verticalScopeComponent = new GUILayout.VerticalScope("box"))
                                            {
                                                Color oldGUIComponentColor = GUI.color;
                                                using (var horizontalScopeItem = new GUILayout.HorizontalScope("box"))
                                                {
                                                    volumeComponent.active = (GUILayout.Toggle(volumeComponent.active, string.Empty));
                                                    if (!volumeComponent.active)
                                                    {
                                                        GUI.color = Color.gray;
                                                    }

                                                    float oldFixedWidth = GUI.skin.button.fixedWidth;
                                                    GUI.skin.button.fixedWidth = GUI.skin.button.fontSize * 1.5f;
                                                    string volumeComponentButtonString = (_showVolumeComponentIndex == (i + 1) ? BLACK_DOWN_TRIANGLE : BLACK_RIGHT_TRIANGLE);
                                                    if (GUILayout.Button(volumeComponentButtonString))
                                                    {
                                                        if (_showVolumeComponentIndex == (i + 1))
                                                        {
                                                            _showVolumeComponentIndex = 0;
                                                        }
                                                        else
                                                        {
                                                            _showVolumeComponentIndex = i + 1;
                                                        }
                                                    }
                                                    GUI.skin.button.fixedWidth = oldFixedWidth;

                                                    Color oldGUIComponentHeadingColor = GUI.color;
                                                    FontStyle oldGUIComponentHeadingFontStyle = GUI.skin.label.fontStyle;
                                                    if (_showVolumeComponentIndex == i + 1)
                                                    {
                                                        GUI.color *= Color.yellow;
                                                        GUI.skin.label.fontStyle = FontStyle.Bold;
                                                    }
                                                    GUILayout.Label(volumeComponent.name);
                                                    GUI.skin.label.fontStyle = oldGUIComponentHeadingFontStyle;
                                                    GUI.color = oldGUIComponentHeadingColor;
                                                }

                                                // do type check and call this again
                                                if (_showVolumeComponentIndex == (i + 1))
                                                {
                                                    using (var horizontalScopeItem = new GUILayout.HorizontalScope("box"))
                                                    {
                                                        GUILayout.Space(GUI.skin.label.fontSize * 1.5f);
                                                        ShowPropertiesAndFieldsForType(volumeComponent.GetType(), volumeComponent, recursionLevel);
                                                    }
                                                }

                                                GUI.color = oldGUIComponentColor;
                                            }
                                        }
                                    }
                                }
                                else
                                {
                                    GUILayout.Label("None (" + memberType.Name + ")");
                                }
                            }
                            else if (memberType == typeof(Matrix4x4)) // && memberType != obj.GetType()
                            {
                                Matrix4x4 matrix4X4 = (Matrix4x4)value;

                                if (matrix4X4.ValidTRS())
                                {
                                    ShowPropertiesAndFieldsForType(memberType, value, recursionLevel);
                                }
                                else
                                {
                                    GUILayout.Label(matrix4X4.ToString());
                                }
                            }
                            else if (memberType.Name == "TransformHandle") // not available in Unity 2022
                            {
                                if (!Activator.CreateInstance(memberType).Equals(value))
                                {
                                    ShowPropertiesAndFieldsForType(memberType, value, recursionLevel);
                                }
                                else
                                {
                                    GUILayout.Label("None (" + memberType.Name + ")");
                                }
                            }
                            else if (memberType.IsSubclassOf(typeof(Component)))
                            {
                                Component component = (Component)value;

                                if (component != null)
                                {
                                    ShowPropertiesAndFieldsForType(memberType, value, recursionLevel);
                                }
                                else
                                {
                                    GUILayout.Label("None (" + memberType.Name + ")");
                                }
                            }
                            else if (memberType == typeof(Mesh))
                            {
                                Mesh mesh = (Mesh)value;

                                if (mesh != null)
                                {
                                    if (!mesh.isReadable)
                                    {
                                        using (var verticalScopeMesh = new GUILayout.VerticalScope("box"))
                                        {
                                            Color oldLabelColor = GUI.color;
                                            GUI.color = color_orangeRed;
                                            GUILayout.Label("In mesh '" + mesh.name + "' isReadable is false.");
                                            GUILayout.Label("Read / Write must be enabled in import settings.");
                                            GUI.color = oldLabelColor;
                                        }
                                    }
                                    else
                                    {
                                        ShowPropertiesAndFieldsForType(memberType, value, recursionLevel);
                                    }
                                }
                                else
                                {
                                    GUILayout.Label("None (" + memberType.Name + ")");
                                }
                            }
                            else if (memberType == typeof(UnityEngine.Object))
                            {
                                UnityEngine.Object objectValue = (UnityEngine.Object)value;
                                if (objectValue != null)
                                {
                                    GUILayout.Label(objectValue.name);
                                }
                                else
                                {
                                    GUILayout.Label("None (" + memberType.Name + ")");
                                }
                            }
                            else
                            {
                                object convertedObject = Convert.ChangeType(value, memberType);
                                if (convertedObject != null)
                                {
                                    ShowPropertiesAndFieldsForType(memberType, value, recursionLevel);
                                }
                                else
                                {
                                    GUILayout.Label("None + (" + memberType.Name + ")");
                                }
                            }
                        }
                        else
                        {
                            GUILayout.Label(value.ToString());
                        }
                        GUI.color = oldGUIColor;
                    }
                    else
                    {
                        GUILayout.Label(value.ToString());
                    }
                    GUI.skin.textField.fixedWidth = oldTextFieldFixedWidth;
                }
                else
                {
                    GUILayout.Label("None (" + memberType.Name + ")");
                }
            }
        }

        private bool _showComponentHandlerExternalDetails = false;

        private void ExecuteComponentHandlersForType(Type componentType, Component currentComponent)
        {
            IEnumerable<MethodInfo> queryName, queryParameter;
            List<MethodInfo> list = new List<MethodInfo>();

            string assemblyName = "Assembly-CSharp";
            Assembly assembly = Assembly.Load(assemblyName);

            if (assembly != null)
            {
                queryName = from type in assembly.GetTypes()
                            where type.Name == COMPONENT_HANDLER_EXTERNAL_CLASS_NAME
                            where type.IsSealed && type.IsAbstract && !type.IsGenericType && !type.IsNested
                            from method in type.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
                            where method.IsDefined(typeof(ExtensionAttribute), false)
                            where (method.Name == COMPONENT_HANDLER_METHOD_NAME)
                            where method.GetParameters().Length > 0
                            select method;

                queryParameter = from method in queryName
                                    where (componentType.IsSubclassOf(method.GetParameters()[0].ParameterType))
                                    select method;

                list.AddRange(queryParameter.ToList<MethodInfo>());

                queryParameter = from method in queryName
                                    where (componentType == method.GetParameters()[0].ParameterType)
                                    select method;

                list.AddRange(queryParameter.ToList<MethodInfo>());

                if (list.Count > 0)
                {
                    GUIStyle labelStyle = GUI.skin.label;
                    GUIStyle buttonStyle = GUI.skin.button;

                    using (var horizontalScope = new GUILayout.HorizontalScope("box"))
                    {
                        float oldFixedWidth = buttonStyle.fixedWidth;
                        buttonStyle.fixedWidth = buttonStyle.fontSize * 1.5f;
                        string buttonString = (_showComponentHandlerExternalDetails ? BLACK_DOWN_TRIANGLE : BLACK_RIGHT_TRIANGLE);
                        if (GUILayout.Button(buttonString))
                        {
                            _showComponentHandlerExternalDetails = !_showComponentHandlerExternalDetails;
                            _showClassIndex = 0;
                        }
                        buttonStyle.fixedWidth = oldFixedWidth;

                        FontStyle oldFontStyle = labelStyle.fontStyle;
                        labelStyle.fontStyle = FontStyle.Bold;
                        labelStyle.stretchWidth = true;
                        GUILayout.Label("{" + COMPONENT_HANDLER_EXTERNAL_CLASS_NAME + "}");
                        labelStyle.stretchWidth = false;
                        labelStyle.fontStyle = oldFontStyle;
                    }
                }

                if (_showComponentHandlerExternalDetails)
                {
                    foreach (MethodInfo methodEntry in list)
                    {
                        GUILayout.Label("(" + methodEntry.GetParameters()[0].ParameterType.Name + ")");
                        methodEntry.Invoke(currentComponent, new System.Object[] { currentComponent });
                    }
                }
            }
        }
    }
}