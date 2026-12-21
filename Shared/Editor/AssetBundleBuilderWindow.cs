using System.IO;
using Monopoly.Shared.Storage;
using UnityEditor;
using UnityEngine;

namespace Monopoly.Shared.Editor
{
    public class AssetBundleBuilderWindow : EditorWindow
    {
        private BuildTarget _buildTarget = BuildTarget.StandaloneWindows64;

        [MenuItem("Tools/Monopoly/AssetBundle Builder")]
        public static void ShowWindow()
        {
            GetWindow<AssetBundleBuilderWindow>("Monopoly AssetBundle Builder");
        }

        private void OnGUI()
        {
            GUILayout.Label("Thai Monopoly 3D — AssetBundle Builder", EditorStyles.boldLabel);
            GUILayout.Space(8);

            string outputDir = ConfigStorageService.GetAssetBundlesDirectory();
            EditorGUILayout.HelpBox(
                "1. นำเข้าไฟล์โมเดล 3D (.fbx/.obj/.prefab) เข้ามาในโฟลเดอร์ Assets ของโปรเจกต์\n" +
                "2. คลิกที่ Prefab แล้วกำหนดชื่อ AssetBundle ที่ด้านล่างของ Inspector (เช่น custom_tokens.bundle)\n" +
                "3. กดปุ่ม Build ด้านล่างเพื่อสร้างไฟล์ .bundle ลงใน SharedData/AssetBundles\n" +
                "4. เปิดโปรแกรม MonopolyAdmin เพื่อเลือกไฟล์ .bundle และผูกกับ Object ในเกมได้ทันที",
                MessageType.Info);

            EditorGUILayout.LabelField("Output Folder:", outputDir);
            _buildTarget = (BuildTarget)EditorGUILayout.EnumPopup("Target Platform", _buildTarget);

            GUILayout.Space(10);
            if (GUILayout.Button("Build All AssetBundles to SharedData", GUILayout.Height(36)))
            {
                BuildBundles(outputDir, _buildTarget);
            }

            if (GUILayout.Button("Open SharedData/AssetBundles Folder", GUILayout.Height(28)))
            {
                Directory.CreateDirectory(outputDir);
                EditorUtility.RevealInFinder(outputDir);
            }
        }

        public static void BuildBundles(string outputDir, BuildTarget target)
        {
            if (!Directory.Exists(outputDir))
                Directory.CreateDirectory(outputDir);

            BuildPipeline.BuildAssetBundles(
                outputDir,
                BuildAssetBundleOptions.None,
                target);

            Debug.Log($"[Monopoly] AssetBundles built successfully to: {outputDir}");
            EditorUtility.DisplayDialog("Build Complete", $"AssetBundles ถูกสร้างเรียบร้อยแล้วที่:\n{outputDir}", "ตกลง");
        }
    }
}
