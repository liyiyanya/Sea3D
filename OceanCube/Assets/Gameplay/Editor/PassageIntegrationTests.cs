using System;
using UnityEditor;
using UnityEngine;
using static OceanCube.Gameplay.PassageBlockage;

namespace OceanCube.Gameplay.Editor
{
    public static class PassageIntegrationTests
    {
        [MenuItem("一立方海/测试/G03 预览与确认")]
        public static void Verify()
        {
            string json = Resources.Load<TextAsset>("level01").text;
            var game = new Voyage(json);
            var original = new Voyage(json);
            Check(game.Bridge == null, "首关默认启用了试验");
            Check(!game.Inspect("L").CanSail && game.Inspect("L").Candidate == null &&
                !game.Sail(null) && !game.CanUndo && game.Current.left == 5, "起点不存在的航道");

            var normal = BridgeTrial.At(0);
            foreach (var edge in game.edges)
            {
                bool entry = edge.to == "BRIDGE";
                Check(normal.Measure(edge).HasValue == entry, "标定范围 " + edge.from + edge.move);
            }

            CheckEntry(game, "R", "L", false);
            CheckEntry(game, "RRR", "R", true);
            Check(original.Bridge == null && !original.CanUndo && original.Current.Equals(original.initial),
                "两个航次互相影响");

            game.Bridge = normal;
            Follow(game, "RLL");
            Check(game.Current.outcome == "won" && game.Current.left == 2 && !game.Current.whale, "三步送达");
            Follow(game, "RRRRL");
            Check(game.Current.outcome == "won" && game.Current.left == 0 && game.Current.whale, "末步双救援");
            Follow(game, "RLRLR");
            Check(game.Current.outcome == "lost" && !game.Inspect("L").CanSail, "失败不能继续走");
            game.Undo();
            Step(game, "L");
            Check(game.Current.outcome == "won" && game.Current.left == 0, "失败撤销改道");
            Follow(game, "RRRRR");
            Check(game.Current.outcome == "lost" && game.Current.whale, "放鲸未送达仍失败");
            Check(game.Bridge == normal, "重来意外清除了本航次试验配置");

            CheckExtendedDirections(json);
            Debug.Log("G03_OK 两处进桥、四档水位、过期预览、扩展方向、撤销和结局");
        }

        static void CheckEntry(Voyage game, string prefix, string move, bool release)
        {
            game.Bridge = null;
            Follow(game, prefix.Substring(0, prefix.Length - 1));
            var previous = game.Current;
            string lastMove = prefix.Substring(prefix.Length - 1);
            Step(game, lastMove);
            var unmeasured = game.Inspect(move);
            Check(unmeasured.CanSail && !unmeasured.Clearance.HasValue, prefix + " 默认行为");
            var entry = unmeasured.Candidate;
            var before = game.Current;

            void Water(float y, float depth, float height, PassageBlockage expected)
            {
                game.Bridge = BridgeTrial.At(y);
                var option = game.Inspect(move);
                string context = $"{prefix} → {move} 水位 {y}";
                Check(option.Candidate == entry && option.Clearance.HasValue, context + " 航段");
                var reading = option.Clearance.Value;
                Check(Math.Abs(reading.AvailableDepth - depth) < 1e-6f &&
                    Math.Abs(reading.AvailableHeadroom - height) < 1e-6f &&
                    reading.Blockage == expected && option.CanSail == (expected == None), context + " 测算");
                Check(game.Preview(move) == (option.CanSail ? entry : null) &&
                    game.Current.Equals(before), context + " 预览影响状态");
                if (!option.CanSail)
                {
                    string reason = expected == InsufficientDepth ? "水深不足" : "桥下过低";
                    Check(option.Hint.Contains(reason), context + " 阻塞提示");
                    Check(!game.Sail(entry) && game.Current.Equals(before), context + " 旧预览绕过限制");
                }
            }

            Water(0, 1.20f, .92f, None);
            Water(.05f, 1.25f, .87f, InsufficientHeadroom);
            Water(-1.04f, .16f, 1.96f, InsufficientDepth);
            game.Undo();
            Check(game.Current.Equals(previous), "阻塞额外写入了撤销历史");
            Step(game, lastMove);
            Water(.03f, 1.23f, .89f, None);
            Step(game, move);
            var after = game.Current;
            Check(after.node == "BRIDGE" && after.left == before.left - 1 &&
                after.gate == release && after.whale == release, "通过时的事件");
            Check(!game.Sail(entry) && game.Current.Equals(after), "重复提交");
            game.Undo();
            Check(game.Current.Equals(before), "撤销未完整还原");
        }

        // 对照美术分支的内存扩展方式，无需引用未合并的 HarborArt 资源。
        static void CheckExtendedDirections(string json)
        {
            var game = new Voyage(json) { Bridge = BridgeTrial.At(.05f) };
            var up = new Route { from = "PORT", pose = 0, move = "U", to = "STATION", nextPose = 4, @event = "board" };
            var down = new Route { from = "STATION", pose = 4, move = "D", to = "BRIDGE", nextPose = 0 };
            game.edges = new[] { up, down };
            Check(!game.Inspect("U").Clearance.HasValue, "扩展姿态误套四向截面");
            Step(game, "U");
            Check(game.Preview("D") == null && !game.Sail(down) && game.Current.left == 4, "扩展进桥未拦截");
            game.Bridge = BridgeTrial.At(0);
            Step(game, "D");
            Check(game.Current.node == "BRIDGE" && game.Current.pose == 0, "扩展进桥未复位");
        }

        static void Follow(Voyage game, string moves)
        {
            game.Reset();
            foreach (char move in moves) Step(game, move.ToString());
        }

        static void Step(Voyage game, string move)
        {
            var route = game.Preview(move);
            Check(route != null && game.Sail(route), game.Current.node + " 无法航行 " + move);
        }

        static void Check(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException("G03 " + message);
        }
    }
}
