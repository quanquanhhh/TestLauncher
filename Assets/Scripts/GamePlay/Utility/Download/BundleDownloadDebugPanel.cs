#if UNITY_EDITOR || DEVELOPMENT_BUILD

using System.Collections.Generic;
using UnityEngine;
using Foundation;

public class BundleDownloadDebugPanel : MonoBehaviour
{
    private bool _show;
    private Vector2 _scroll;

    private GUIStyle _buttonStyle;
    private GUIStyle _panelStyle;
    private GUIStyle _headerStyle;
    private GUIStyle _blackStyle;
    private GUIStyle _redStyle;
    private GUIStyle _yellowStyle;
    private GUIStyle _greenStyle;
    private GUIStyle _grayStyle;

    private Texture2D _whiteTex;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoCreate()
    {
        var obj = new GameObject("BundleDownloadDebugPanel");
        DontDestroyOnLoad(obj);
        obj.AddComponent<BundleDownloadDebugPanel>();
    }

    private void OnGUI()
    {
        InitStyle();

        float btnW = 260f;
        float btnH = 70f;
        float bottomOffset = 30f;

        float btnX = (Screen.width - btnW) * 0.5f;
        float btnY = Screen.height - btnH - bottomOffset;

        if (GUI.Button(new Rect(btnX, btnY, btnW, btnH),
                _show ? "Hide Bundles" : "Show Bundles",
                _buttonStyle))
        {
            _show = !_show;
        }

        if (!_show)
            return;

        DrawPanel();
    }

    private void DrawPanel()
    {
        float x = 20f;
        float y = 105f;
        float w = Mathf.Min(Screen.width - 40f, 1180f);
        float h = Screen.height - 300f;

        if (w <= 100f || h <= 100f)
            return;

        GUI.Box(new Rect(x, y, w, h), GUIContent.none, _panelStyle);

        GUILayout.BeginArea(new Rect(x + 15f, y + 15f, w - 30f, h - 30f));

        GUILayout.Label("Bundle Download Progress", _headerStyle);

        string debugInfo = "No BundleDownloader";
        List<BundleDownloadGroupProgress> groups = null;

        if (BundleDownloader.Instance != null)
        {
            debugInfo = BundleDownloader.Instance.GetDebugInfo();
            groups = BundleDownloader.Instance.GetAllGroupProgressSnapshot();
        }

        GUILayout.Label(debugInfo, _blackStyle);
        GUILayout.Space(8);

        DrawTitleRow();

        _scroll = GUILayout.BeginScrollView(_scroll);

        if (groups == null || groups.Count == 0)
        {
            GUILayout.Label("No download group yet.", _grayStyle);
        }
        else
        {
            foreach (var group in groups)
            {
                DrawGroup(group);
                GUILayout.Space(8);
            }
        }

        GUILayout.EndScrollView();

        GUILayout.EndArea();
    }

    private void DrawTitleRow()
    {
        GUILayout.BeginHorizontal();

        GUILayout.Label("groupId", _headerStyle, GUILayout.Width(210));
        GUILayout.Label("tags", _headerStyle, GUILayout.Width(360));
        GUILayout.Label("progress", _headerStyle, GUILayout.Width(130));
        GUILayout.Label("state", _headerStyle, GUILayout.Width(140));
        GUILayout.Label("info", _headerStyle, GUILayout.Width(260));

        GUILayout.EndHorizontal();

        GUILayout.Space(4);
    }

    private void DrawGroup(BundleDownloadGroupProgress group)
    {
        if (group == null)
            return;

        GUIStyle style = GetGroupStyle(group);

        string tags = GetGroupTags(group);
        string progress = Mathf.RoundToInt(group.Progress * 100f) + "%";
        string state = group.State.ToString();
        string info = group.Priority ? "Priority" : "Normal";

        GUILayout.BeginHorizontal();

        GUILayout.Label(group.GroupId, style, GUILayout.Width(210));
        GUILayout.Label(tags, style, GUILayout.Width(360));
        GUILayout.Label(progress, style, GUILayout.Width(130));
        GUILayout.Label(state, style, GUILayout.Width(140));
        GUILayout.Label(info, style, GUILayout.Width(260));

        GUILayout.EndHorizontal();

        foreach (var item in group.TagProgress)
        {
            DrawTag(item.Value, group.Priority);
        }

        if (!string.IsNullOrEmpty(group.Error))
        {
            GUILayout.Label("Error: " + group.Error, _grayStyle);
        }
    }

    private void DrawTag(BundleDownloadTagProgress tag, bool groupPriority)
    {
        if (tag == null)
            return;

        GUIStyle style = GetTagStyle(tag, groupPriority);

        string progress = Mathf.RoundToInt(tag.Progress * 100f) + "%";

        string countInfo = "";
        if (tag.TotalCount > 0)
            countInfo = tag.CurrentCount + "/" + tag.TotalCount;

        string byteInfo = "";
        if (tag.TotalBytes > 0)
            byteInfo = FormatBytes(tag.CurrentBytes) + "/" + FormatBytes(tag.TotalBytes);

        GUILayout.BeginHorizontal();

        GUILayout.Label("  - " + tag.Tag, style, GUILayout.Width(570));
        GUILayout.Label(progress, style, GUILayout.Width(130));
        GUILayout.Label(tag.State.ToString(), style, GUILayout.Width(140));
        GUILayout.Label(countInfo + "  " + byteInfo, style, GUILayout.Width(260));

        GUILayout.EndHorizontal();

        if (!string.IsNullOrEmpty(tag.Error))
        {
            GUILayout.Label("      Error: " + tag.Error, _grayStyle);
        }
    }

    private GUIStyle GetGroupStyle(BundleDownloadGroupProgress group)
    {
        if (group.State == EBundleDownloadState.Downloading)
            return _redStyle;

        if (group.State == EBundleDownloadState.Success)
            return _greenStyle;

        if (group.State == EBundleDownloadState.Failed)
            return _grayStyle;

        if (group.Priority)
            return _yellowStyle;

        return _blackStyle;
    }

    private GUIStyle GetTagStyle(BundleDownloadTagProgress tag, bool groupPriority)
    {
        if (tag.State == EBundleDownloadState.Downloading)
            return _redStyle;

        if (tag.State == EBundleDownloadState.Success)
            return _greenStyle;

        if (tag.State == EBundleDownloadState.Failed)
            return _grayStyle;

        if (groupPriority)
            return _yellowStyle;

        return _blackStyle;
    }

    private string GetGroupTags(BundleDownloadGroupProgress group)
    {
        if (group == null || group.TagProgress == null || group.TagProgress.Count == 0)
            return "";

        var list = new List<string>();

        foreach (var item in group.TagProgress)
        {
            list.Add(item.Key);
        }

        return string.Join(",", list.ToArray());
    }

    private string FormatBytes(long bytes)
    {
        if (bytes <= 0)
            return "0B";

        float kb = bytes / 1024f;
        if (kb < 1024f)
            return kb.ToString("F1") + "KB";

        float mb = kb / 1024f;
        if (mb < 1024f)
            return mb.ToString("F1") + "MB";

        float gb = mb / 1024f;
        return gb.ToString("F2") + "GB";
    }

    private void InitStyle()
    {
        if (_buttonStyle != null)
            return;

        _whiteTex = MakeTex(new Color(1f, 1f, 1f, 0.95f));

        _buttonStyle = new GUIStyle(GUI.skin.button);
        _buttonStyle.fontSize = 24;
        _buttonStyle.fontStyle = FontStyle.Bold;

        _panelStyle = new GUIStyle(GUI.skin.box);
        _panelStyle.normal.background = _whiteTex;

        _headerStyle = new GUIStyle(GUI.skin.label);
        _headerStyle.fontSize = 22;
        _headerStyle.fontStyle = FontStyle.Bold;
        _headerStyle.normal.textColor = Color.black;

        _blackStyle = CreateLabelStyle(Color.black);
        _redStyle = CreateLabelStyle(Color.red);
        _yellowStyle = CreateLabelStyle(new Color(0.95f, 0.55f, 0f));
        _greenStyle = CreateLabelStyle(new Color(0f, 0.45f, 0.1f));
        _grayStyle = CreateLabelStyle(Color.gray);
    }

    private GUIStyle CreateLabelStyle(Color color)
    {
        var style = new GUIStyle(GUI.skin.label);
        style.fontSize = 20;
        style.normal.textColor = color;
        return style;
    }

    private Texture2D MakeTex(Color color)
    {
        var tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, color);
        tex.Apply();
        return tex;
    }
}

#endif