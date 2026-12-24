using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// Makes Assets/Resources/UI/panel.asset the first time the project is opened, so nobody has to. GameUi can
/// make its panel settings in code, but a build only includes the shaders UI Toolkit draws with if some asset
/// refers to them, and a PanelSettings asset does. Every value in it is overridden at runtime.
/// </summary>
[InitializeOnLoad]
static class UiPanelAsset
{
	const string Path = "Assets/Resources/UI/panel.asset";

	static UiPanelAsset() => EditorApplication.delayCall += Make;

	static void Make()
	{
		if (File.Exists(Path) || !AssetDatabase.IsValidFolder("Assets/Resources/UI")) return;
		PanelSettings panel = ScriptableObject.CreateInstance<PanelSettings>();
		panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>("Assets/Resources/UI/theme.tss");
		AssetDatabase.CreateAsset(panel, Path);
		AssetDatabase.SaveAssets();
	}
}
