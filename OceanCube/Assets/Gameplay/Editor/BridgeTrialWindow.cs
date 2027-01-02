using UnityEditor;
using UnityEngine;

namespace OceanCube.Gameplay.Editor
{
    // 仅供编辑器试航。沿用 A03 的居中直行入口，未写入关卡或场景。
    static class BridgeTrial
    {
        public static BridgePassage At(float waterY) => new BridgePassage(new[]
        {
            new Vector3(-.30f, -1.20f, 1.17f), new Vector3(.30f, -1.20f, 1.17f),
            new Vector3(.30f, .92f, 1.17f), new Vector3(-.30f, .92f, 1.17f)
        }, .19f, .89f, waterY);
    }

    public sealed class BridgeTrialWindow : EditorWindow
    {
        static readonly string[] Modes =
        {
            "关闭 · 沿用原航线", "正常水位  0.00", "临界水位  +0.03",
            "高水位  +0.05", "低水位  −1.04"
        };
        static readonly float[] Levels = { 0f, .03f, .05f, -1.04f };

        OceanGame game;
        Voyage target;
        BridgePassage installed;
        int mode;

        [MenuItem("一立方海/玩法/G03 断桥试航")]
        public static void Open()
        {
            var window = GetWindow<BridgeTrialWindow>("断桥试航");
            window.minSize = new Vector2(325, 300);
        }

        void OnInspectorUpdate() => Repaint();
        void OnDisable() => Detach();

        void Detach()
        {
            if (target != null && target.Bridge == installed) target.Bridge = null;
            target = null;
            installed = null;
            mode = 0;
        }

        void SelectMode(Voyage current, int next)
        {
            if (!game.CanChangeTrial || current.Bridge != installed) return;
            if (next == 0)
            {
                Detach();
                return;
            }
            target = current;
            installed = BridgeTrial.At(Levels[next - 1]);
            current.Bridge = installed;
            mode = next;
        }

        void OnGUI()
        {
            EditorGUILayout.LabelField("失落的灯塔  /  G03", EditorStyles.boldLabel);
            if (EditorApplication.isPlaying && !game) game = FindObjectOfType<OceanGame>();
            var current = EditorApplication.isPlaying && game ? game.TrialVoyage : null;
            if (target != null && target != current) Detach();
            if (current == null)
            {
                EditorGUILayout.HelpBox("打开首关场景并按播放。将本窗口停靠在 Game 视图旁，再选择试验水位。", MessageType.Info);
                return;
            }
            if (current.Bridge != installed)
            {
                EditorGUILayout.HelpBox("当前航次已有独立的断桥配置，试航工具不会覆盖它。", MessageType.Warning);
                return;
            }

            using (new EditorGUI.DisabledScope(!game.CanChangeTrial))
            {
                int next = EditorGUILayout.Popup("试验水位", mode, Modes);
                if (next != mode) SelectMode(current, next);
            }

            if (!game.CanChangeTrial)
                EditorGUILayout.HelpBox("请取消预览或等船停稳。结束时可重来或再次出航。", MessageType.Info);
            if (installed == null)
            {
                EditorGUILayout.HelpBox("选择水位后，在 Game 视图前往车站或水闸，尝试驶入断桥。", MessageType.Info);
                return;
            }

            var s = current.Current;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField($"水面 Y  {installed.WaterY:F2}     余 {s.left} 步", EditorStyles.boldLabel);
            bool found = false;
            foreach (var edge in current.edges)
            {
                if (edge.from != s.node || edge.pose != s.pose) continue;
                var preview = current.Inspect(edge.move);
                if (!preview.Clearance.HasValue) continue;

                found = true;
                var r = preview.Clearance.Value;
                string from = edge.from == "GATE" ? "水闸" : "车站";
                EditorGUILayout.LabelField($"{from} → 断桥    {edge.move}", EditorStyles.boldLabel);
                EditorGUILayout.LabelField("水深 / 吃水", $"{r.AvailableDepth:F2} / {installed.Draft:F2}");
                EditorGUILayout.LabelField("净高 / 船高", $"{r.AvailableHeadroom:F2} / {installed.HeightAboveWater:F2}");
                EditorGUILayout.HelpBox(preview.Hint, preview.CanSail ? MessageType.Info : MessageType.Warning);
            }
            if (!found) EditorGUILayout.LabelField("当前没有已标定的进桥航段。");

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("试验水位只影响进桥判断，画面仍用原水位。高、低水位会封住所有进桥路线，调回正常水位即可继续。关闭窗口即停止试验。", EditorStyles.wordWrappedLabel);
        }
    }
}
