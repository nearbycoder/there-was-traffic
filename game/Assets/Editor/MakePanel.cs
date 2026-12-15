using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>Makes the panel settings the interface is drawn with. Run once: the asset is part of the project.</summary>
public static class MakePanel
{
    [MenuItem("Tools/Make interface panel")]
    public static void Make()
    {
        const string path = "Assets/Resources/UI/Panel.asset"; var p = AssetDatabase.LoadAssetAtPath<PanelSettings>(path);
        if (!p) { p = ScriptableObject.CreateInstance<PanelSettings>(); AssetDatabase.CreateAsset(p, path); }
        p.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>("Assets/Resources/UI/Theme.tss"); p.scaleMode = PanelScaleMode.ConstantPixelSize; p.scale = 1; p.sortingOrder = 10; p.clearColor = false;
        EditorUtility.SetDirty(p); AssetDatabase.SaveAssets();
    }
}
