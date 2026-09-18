using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.Profiling;

namespace Anexas.DeviceToolsIMGUI
{
    ///<summary>
    /// This class lists Unity Objects and how much memory they consume.
    ///</summary>
    public class DeviceMemoryProfilerIMGUI : MonoBehaviour
    {
        // Some colors are not available in Unity 2022.

        // Color Preset of @@RGBA(1f, 0.5490196f, 0f, 1f)@@
        public static Color color_darkOrange { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new Color(1f, 0.5490196f, 0f, 1f); }
        // Color Preset of @@RGBA(1f, 0.6470588f, 0f, 1f)@@
        public static Color color_orange { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new Color(1f, 0.6470588f, 0f, 1f); }
        // Color Preset of @@RGBA(1f, 0.2705882f, 0f, 1f)@@
        public static Color color_orangeRed { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new Color(1f, 0.2705882f, 0f, 1f); }
        // Color Preset of @@RGBA(0.8627452f, 0.1921569f, 0.1960784f, 1f)@@
        public static Color color_softRed { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => new Color(0.8627452f, 0.1921569f, 0.1960784f, 1f); }

        private static DeviceMemoryProfilerIMGUI _instance = null;
        public static DeviceMemoryProfilerIMGUI Instance
        {
            get
            {
                if (_instance == null)
                {
                    GameObject deviceMemoryProfilerIMGUI = new GameObject("DeviceMemoryProfilerIMGUI");
                    _instance = deviceMemoryProfilerIMGUI.AddComponent<DeviceMemoryProfilerIMGUI>();
                    deviceMemoryProfilerIMGUI.hideFlags = HideFlags.HideInHierarchy;
                    GameObject.DontDestroyOnLoad(deviceMemoryProfilerIMGUI);
                }
                return _instance;
            }
        }

        private bool _show = false;
        public bool Show
        {
            get { return _show; }
            set { _show = value; }
        }

        private bool _minimize = false;

        static private string BLACK_LEFT = "\u25C0";
        static private string BLACK_RIGHT = "\u25B6";
        static private string BLACK_UP = "\u25B2";
        static private string BLACK_DOWN = "\u25BC";

        [Serializable]
        private struct UnityObjectData
        {
            public string name;
            public string type;
            public long size;
            public int originalIndex;
            public string additionalData;
            public bool additionalDataHighlight;

            public static int sortDirection = DEFAULT_SORT_DIRECTION;

            public static int SortByName(UnityObjectData objA, UnityObjectData objB)
            {
                if (sortDirection == 0)
                {
                    return objA.name.CompareTo(objB.name);
                }
                else
                {
                    return objB.name.CompareTo(objA.name);
                }
            }

            public static int SortBySize(UnityObjectData objA, UnityObjectData objB)
            {
                if (sortDirection == 0)
                {
                    return (objA.size < objB.size ? -1 : ((objA.size == objB.size) ? 0 : 1));
                }
                else
                {
                    return (objB.size < objA.size ? -1 : ((objB.size == objA.size) ? 0 : 1));
                }
            }
        }

        private static Type objectType = typeof(UnityEngine.Object);
        private static string _className = objectType.FullName;
        private static string _assemblyName = "UnityEngine.CoreModule";

        private List<UnityObjectData> _objectDataList = new List<UnityObjectData>();

        private long _totalBytes = 0;
        private int _pageNum = 0;

        private const int DEFAULT_PAGE_SIZE_INDEX = 0;
        private int _pageSizeIndex = DEFAULT_PAGE_SIZE_INDEX;
        private static readonly string[] _pageSizeStrings = { "10", "25", "50", "100", "250", "500" };
        private static readonly int[] _pageSizeArray = { 10, 25, 50, 100, 250, 500 };

        private const int DEFAULT_UNITS = 2;
        private int _units = DEFAULT_UNITS;
        private static readonly string[] _unitsStrings = { "Bytes", "KB", "MB", "GB" };
        private static readonly long[] _unitsDivide = { 1, 1024, 1048576, 1073741824 };

        private const int SORT_BY_SIZE_INDEX = 0;
        private const int SORT_BY_NAME_INDEX = 1;
        private const int DEFAULT_SORT_BY = SORT_BY_SIZE_INDEX;
        private int _sortBy = DEFAULT_SORT_BY;
        private static readonly string[] _sortByStrings = { "Size", "Name"};

        private const int DEFAULT_SORT_DIRECTION = 1;
        private static int SortDirection
        {
            get { return UnityObjectData.sortDirection; }
            set { UnityObjectData.sortDirection = value; }
        }
        private static readonly string[] _sortDirectionStrings = { BLACK_UP, BLACK_DOWN };

        private Vector2 _scrollPosition;

        private float last_minColWidth1 = 0.0f;
        private float last_minColWidth2 = 0.0f;
        private float last_minColWidth3 = 0.0f;
        private float last_minColWidth4 = 0.0f;
        private float last_minColWidth5 = 0.0f;

        private bool _classNameWasOk = true;

        private bool UpdateObjectDataList()
        {
            _className = string.IsNullOrWhiteSpace(_className) ? objectType.FullName : _className;
            string typeString = string.IsNullOrWhiteSpace(_assemblyName) ? _className : _className + ", " + _assemblyName;
            Type type = Type.GetType(typeString);
            if (type == null)
            {
                typeString = _className;
                type = Type.GetType(typeString);
                if (type == null)
                {
                    string assemblyName = "Assembly-CSharp";
                    typeString = _className + ", " + assemblyName;
                    type = Type.GetType(typeString);
                    if (type == null)
                    {
                        assemblyName = "UnityEngine.CoreModule";
                        typeString = _className + ", " + assemblyName;
                        type = Type.GetType(typeString);
                        if (type == null)
                        {
                            if (!_className.Contains("."))
                            {
                                // try a modified name
                                string className = "UnityEngine." + _className;
                                typeString = string.IsNullOrWhiteSpace(_assemblyName) ? className : className + ", " + _assemblyName;
                                type = Type.GetType(typeString);
                                if (type == null)
                                {
                                    // try modified name and assembly name
                                    typeString = className + ", " + assemblyName;
                                    type = Type.GetType(typeString);
                                    if (type == null)
                                    {
                                        return false;
                                    }
                                    _assemblyName = assemblyName;
                                }
                                _className = className;
                            }
                            else
                            {
                                return false;
                            }
                        }
                        else
                        {
                            _assemblyName = assemblyName;
                        }
                    }
                    else
                    {
                        _assemblyName = assemblyName;
                    }
                }
                else
                {
                    _assemblyName = string.Empty;
                }
            }

            if (objectType.IsAssignableFrom(type))
            {
                UnityEngine.Object[] objects = UnityEngine.Resources.FindObjectsOfTypeAll(type);
                _objectDataList.Clear();
                _totalBytes = 0;

                for (int i = 0; i < objects.Length; i++)
                {
                    var obj = objects[i];
                    UnityObjectData uod = new UnityObjectData();
                    uod.type = obj.GetType().ToString();
                    uod.name = obj.name;
                    uod.size = Profiler.GetRuntimeMemorySizeLong(obj);

                    if (obj is Material)
                    {
                        Material mat = obj as Material;
                        if (mat && mat.shader != null)
                        {
                            uod.additionalData = mat.shader.name;
                        }
                    }

                    if (obj is Renderer)
                    {
                        Renderer rend = obj as Renderer;
                        if (rend && rend.sharedMaterial != null)
                        {
                            uod.additionalData = rend.sharedMaterial.name;
                            if (rend.sharedMaterials.Length > 1)
                            {
                                uod.additionalDataHighlight = true;
                            }
                        }
                    }

                    uod.originalIndex = i;
                    _objectDataList.Add(uod);

                    _totalBytes += uod.size;
                }

                SortObjectDataList();

                return true;
            }
            else
            {
                return false;
            }
        }

        private void SortObjectDataList()
        {
            if (_sortBy == SORT_BY_SIZE_INDEX)
            {
                _objectDataList.Sort(UnityObjectData.SortBySize);
                return;
            }
            else
            {
                _objectDataList.Sort(UnityObjectData.SortByName);
            }
        }

        public bool IsCursorLockModeModified { get; private set; } = false;
        CursorLockMode _oldCursorLockMode = CursorLockMode.None;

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
            labelStyle.padding.left = fontSize/5;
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

            using (var verticalScope = new GUILayout.VerticalScope("box"))
            {
                using (var horizontalScope = new GUILayout.HorizontalScope("box"))
                {
                    GUILayout.Space(horizontalPadding);

                    Color oldColor = GUI.color;
                    GUI.color = color_softRed;
                    _show = GUILayout.Toggle(_show, string.Empty);
                    GUI.color = oldColor;
                    if (!_show)
                    {
                        _minimize = false;
                        goto ResetStylesAndReturn;
                    }

                    FontStyle oldFontStyle = labelStyle.fontStyle;
                    labelStyle.fontStyle = FontStyle.Bold;
                    GUILayout.Label("\u24C2");
                    labelStyle.fontStyle = oldFontStyle;

                    GUI.color = Color.yellow;
                    _minimize = !GUILayout.Toggle(!_minimize, string.Empty);
                    GUI.color = oldColor;

                    if (_minimize)
                    {
                        goto ResetStylesAndReturn;
                    }

                    FontStyle oldTextFieldFontStyle = textFieldStyle.fontStyle;
                    if (!_classNameWasOk)
                    {
                        textFieldStyle.fontStyle = FontStyle.BoldAndItalic;
                        GUI.color = color_orangeRed;
                    }

                    _className = GUILayout.TextField(_className);

                    float oldFixedWidth = textFieldStyle.fixedWidth;
                    if (Screen.safeArea.width < textFieldStyle.fontSize * 30)
                    {
                        textFieldStyle.fixedWidth = Screen.safeArea.width / 4;
                    }
                    _assemblyName = GUILayout.TextField(_assemblyName);
                    textFieldStyle.fixedWidth = oldFixedWidth;
                    textFieldStyle.fontStyle = oldTextFieldFontStyle;
                    GUI.color = oldColor;

                    if (GUILayout.Button("Check"))
                    {
                        _classNameWasOk = UpdateObjectDataList();
                        _pageNum = 0;
                    }
                    if (_objectDataList.Count > 0)
                    {
                        oldFixedWidth = buttonStyle.fixedWidth;
                        buttonStyle.fixedWidth = 2 * buttonStyle.fontSize;
                        if (GUILayout.Button("x"))
                        {
                            _objectDataList.Clear();
                        }
                        buttonStyle.fixedWidth = oldFixedWidth;
                    }
                }

                if (_objectDataList.Count > 0)
                {
                    using (var horizontalScope = new GUILayout.HorizontalScope("box"))
                    {
                        GUILayout.Space(horizontalPadding);

                        GUILayout.Label("Count: " + _objectDataList.Count.ToString("N0"));
                        GUILayout.Label("Memory: " + ((float)_totalBytes / (float)_unitsDivide[_units]).ToString("N" + _units * 2));
                        _units = GUILayout.Toolbar(_units, _unitsStrings);
                    }

                    using (var horizontalScope = new GUILayout.HorizontalScope("box"))
                    {
                        GUILayout.Space(horizontalPadding);

                        using (var horizontalScope2 = new GUILayout.HorizontalScope("box"))
                        {
                            Color oldBackgroundColor = GUI.backgroundColor;

                            int totalPages = (_objectDataList.Count / _pageSizeArray[_pageSizeIndex]) + (((_objectDataList.Count % _pageSizeArray[_pageSizeIndex]) > 0) ? 1 : 0);
                            if (totalPages > 0)
                            {
                                if (_pageNum >= totalPages)
                                    _pageNum = totalPages - 1;

                                if (_pageNum == 0)
                                    GUI.backgroundColor = color_softRed;
                                float buttonWidth = 3 * fontSize;
                                buttonStyle.fixedWidth = buttonWidth;
                                if (GUILayout.Button(BLACK_LEFT))
                                {
                                    if (_pageNum > 0)
                                        _pageNum--;
                                }
                                GUI.backgroundColor = oldBackgroundColor;

                                textFieldStyle.fixedWidth = buttonWidth;
                                TextAnchor oldAlignment = textFieldStyle.alignment;
                                textFieldStyle.alignment = TextAnchor.UpperRight;
                                string tryPageNumString = GUILayout.TextField((_pageNum + 1).ToString());
                                int pageNum = -1;
                                bool isNum = int.TryParse(tryPageNumString, out pageNum);
                                if (isNum && pageNum > 0 && pageNum <= totalPages && _pageNum != pageNum - 1)
                                {
                                    _pageNum = pageNum - 1;
                                }
                                textFieldStyle.alignment = oldAlignment;
                                textFieldStyle.fixedWidth = 0;

                                GUILayout.Label("/");
                                GUILayout.Label(totalPages.ToString());

                                if (_pageNum == (totalPages - 1))
                                    GUI.backgroundColor = color_softRed;
                                if (GUILayout.Button(BLACK_RIGHT))
                                {
                                    if (_pageNum < (totalPages - 1))
                                        _pageNum++;
                                }
                                buttonStyle.fixedWidth = 0;
                                GUI.backgroundColor = oldBackgroundColor;
                            }
                        }

                        _pageSizeIndex = GUILayout.Toolbar(_pageSizeIndex, _pageSizeStrings);
                    }

                    int startNum = _pageNum * _pageSizeArray[_pageSizeIndex];
                    int endNum = startNum + _pageSizeArray[_pageSizeIndex];

                    if (endNum > _objectDataList.Count)
                        endNum = _objectDataList.Count;

                    using (var horizontalScope = new GUILayout.HorizontalScope("box"))
                    {
                        GUILayout.Space(horizontalPadding);

                        float oldFixedWidth = buttonStyle.fixedWidth;
                        TextAnchor oldAlignment = buttonStyle.alignment;

                        buttonStyle.alignment = TextAnchor.UpperRight;
                        buttonStyle.fixedWidth = last_minColWidth1;
                        GUI.enabled = false;
                        GUILayout.Button("#");
                        GUI.enabled = true;

                        buttonStyle.alignment = TextAnchor.UpperLeft;
                        buttonStyle.fixedWidth = last_minColWidth2;
                        bool wasCurrentSort = _sortBy == SORT_BY_SIZE_INDEX;
                        string sortDirectionString = wasCurrentSort ? _sortDirectionStrings[SortDirection] : string.Empty;
                        if (GUILayout.Button(_sortByStrings[SORT_BY_SIZE_INDEX] + sortDirectionString))
                        {
                            _sortBy = SORT_BY_SIZE_INDEX;
                            if (wasCurrentSort)
                            {
                                SortDirection = 1 - SortDirection;
                            }
                            SortObjectDataList();
                        }

                        buttonStyle.alignment = TextAnchor.UpperLeft;
                        buttonStyle.fixedWidth = last_minColWidth3;
                        GUI.enabled = false;
                        GUILayout.Button("Type");
                        GUI.enabled = true;

                        buttonStyle.alignment = TextAnchor.UpperLeft;
                        buttonStyle.fixedWidth = last_minColWidth4;
                        wasCurrentSort = _sortBy == SORT_BY_NAME_INDEX;
                        sortDirectionString = wasCurrentSort ? _sortDirectionStrings[SortDirection] : string.Empty;
                        if (GUILayout.Button(_sortByStrings[SORT_BY_NAME_INDEX] + sortDirectionString))
                        {
                            _sortBy = SORT_BY_NAME_INDEX;
                            if (wasCurrentSort)
                            {
                                SortDirection = 1 - SortDirection;
                            }
                            SortObjectDataList();
                        }

                        buttonStyle.alignment = TextAnchor.UpperLeft;
                        buttonStyle.fixedWidth = last_minColWidth5;
                        GUI.enabled = false;
                        GUILayout.Button("");
                        GUI.enabled = true;

                        buttonStyle.fixedWidth = oldFixedWidth;
                        buttonStyle.alignment = oldAlignment;
                    }

                    using (var scrollViewScope = new GUILayout.ScrollViewScope(_scrollPosition))
                    {
                        _scrollPosition = scrollViewScope.scrollPosition;

                        GUIContent guiContent;
                        float oldFixedWidth = labelStyle.fixedWidth;
                        TextAnchor oldAlignment = labelStyle.alignment;
                        float minColWidth1 = 0.0f;
                        float minColWidth2 = 0.0f;
                        float minColWidth3 = 0.0f;
                        float minColWidth4 = 0.0f;
                        float minColWidth5 = 0.0f;

                        for (int i = startNum; i < endNum; i++)
                        {
                            var obj = _objectDataList[i];
                            using (var horizontalScope = new GUILayout.HorizontalScope("box"))
                            {
                                GUILayout.Space(horizontalPadding);

                                float labelMinWidth;
                                float labelMaxWidth;

                                // Col 1
                                guiContent = new GUIContent((i + 1).ToString() + ".");
                                labelStyle.alignment = TextAnchor.UpperRight;
                                labelStyle.fixedWidth = 0;
                                labelStyle.CalcMinMaxWidth(guiContent, out labelMinWidth, out labelMaxWidth);
                                if (minColWidth1 < labelMinWidth)
                                {
                                    minColWidth1 = labelMinWidth;
                                }
                                labelStyle.fixedWidth = last_minColWidth1;
                                GUILayout.Label(guiContent);

                                // Col 2
                                guiContent = new GUIContent(((float)obj.size / (float)_unitsDivide[_units]).ToString("N" + _units * 2));
                                labelStyle.alignment = TextAnchor.UpperRight;
                                labelStyle.fixedWidth = 0;
                                labelStyle.CalcMinMaxWidth(guiContent, out labelMinWidth, out labelMaxWidth);
                                if (minColWidth2 < labelMinWidth)
                                {
                                    minColWidth2 = labelMinWidth;
                                }
                                labelStyle.fixedWidth = last_minColWidth2;

                                Color oldColor = GUI.color;
                                if (obj.size >= 104857600)
                                {
                                    GUI.color = Color.red;
                                }
                                else if (obj.size >= 52428800)
                                {
                                    GUI.color = color_orangeRed;
                                }
                                else if (obj.size >= 10485760)
                                {
                                    GUI.color = color_darkOrange;
                                }
                                else if (obj.size >= 5242880)
                                {
                                    GUI.color = color_orange;
                                }
                                else if (obj.size >= 1048576)
                                {
                                    GUI.color = Color.yellow;
                                }
                                GUILayout.Label(guiContent);
                                GUI.color = oldColor;

                                // Col 3
                                guiContent = new GUIContent(obj.type);
                                labelStyle.alignment = TextAnchor.UpperLeft;
                                labelStyle.fixedWidth = 0;
                                labelStyle.CalcMinMaxWidth(guiContent, out labelMinWidth, out labelMaxWidth);
                                if (minColWidth3 < labelMinWidth)
                                {
                                    minColWidth3 = labelMinWidth;
                                }
                                labelStyle.fixedWidth = last_minColWidth3;
                                if (!obj.type.StartsWith("UnityEngine."))
                                {
                                    GUI.color = Color.yellow;
                                }
                                GUILayout.Label(guiContent);
                                GUI.color = oldColor;

                                // Col 4
                                oldColor = GUI.color;
                                if (!string.IsNullOrWhiteSpace(obj.name))
                                {
                                    guiContent = new GUIContent(obj.name);
                                }
                                else
                                {
                                    GUI.color = color_orange;
                                    guiContent = new GUIContent("<No Name>");
                                }
                                labelStyle.alignment = TextAnchor.UpperLeft;
                                labelStyle.fixedWidth = 0;
                                labelStyle.CalcMinMaxWidth(guiContent, out labelMinWidth, out labelMaxWidth);
                                if (minColWidth4 < labelMinWidth)
                                {
                                    minColWidth4 = labelMinWidth;
                                }
                                labelStyle.fixedWidth = last_minColWidth4;
                                GUILayout.Label(guiContent);
                                GUI.color = oldColor;

                                // Col 5
                                if (!string.IsNullOrWhiteSpace(obj.additionalData))
                                {
                                    oldColor = GUI.color;
                                    guiContent = new GUIContent("(" + obj.additionalData + ")");
                                    labelStyle.alignment = TextAnchor.UpperLeft;
                                    labelStyle.fixedWidth = 0;
                                    if (obj.additionalDataHighlight)
                                    {
                                        GUI.color = Color.yellow;
                                    }
                                    labelStyle.CalcMinMaxWidth(guiContent, out labelMinWidth, out labelMaxWidth);
                                    if (minColWidth5 < labelMinWidth)
                                    {
                                        minColWidth5 = labelMinWidth;
                                    }
                                    labelStyle.fixedWidth = last_minColWidth5;
                                    GUILayout.Label(guiContent);
                                    GUI.color = oldColor;
                                }

                                labelStyle.fixedWidth = oldFixedWidth;
                                labelStyle.alignment = oldAlignment;
                            }
                        }

                        last_minColWidth1 = minColWidth1;
                        last_minColWidth2 = minColWidth2;
                        last_minColWidth3 = minColWidth3;
                        last_minColWidth4 = minColWidth4;
                        last_minColWidth5 = minColWidth5;
                    }
                }
                else
                {
                    _pageNum = 0;
                    _pageSizeIndex = DEFAULT_PAGE_SIZE_INDEX;
                    _units = DEFAULT_UNITS;
                    _sortBy = DEFAULT_SORT_BY;
                    SortDirection = DEFAULT_SORT_DIRECTION;
                    _scrollPosition = Vector2.zero;
                }
                using (var horizontalScope = new GUILayout.HorizontalScope("box"))
                {
                    GUILayout.Space(horizontalPadding);
                    int oldFontSize = labelStyle.fontSize;
                    labelStyle.fontSize = fontSize / 2;
                    GUILayout.Label("Device Memory Profiler IMGUI v1.2.3 \u00A9 2026 Anexas, All Rights Reserved.");
                    labelStyle.fontSize = oldFontSize;
                }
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
    }
}