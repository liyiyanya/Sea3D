using System;
using System.Collections.Generic;
using UnityEngine;

// 只在内存中走首关的两种规则，不依赖场景、摄像机、帧率和存档。
public static class HarborCompassCheck
{
    static readonly string[] Directions = { "U", "UR", "R", "DR", "D", "DL", "L", "UL" };

    static void Check(bool ok, string context)
    {
        if (!ok) throw new InvalidOperationException("八向航行复测失败 · " + context);
    }

    static Turn Follow(Voyage game, string moves)
    {
        game.Reset();
        foreach (string dir in moves.Split(' '))
            Check(game.Sail(game.Preview(dir)), moves + " 在 " + dir + " 处不通");
        return game.Current;
    }

    static void Win(Voyage game, string moves, bool whale)
    {
        Turn s = Follow(game, moves);
        Check(s.outcome == "won" && s.node == "LIGHT" && s.passenger &&
              s.whale == whale && s.left == (whale ? 0 : 2), moves);
    }

    public static void Verify()
    {
        var json = Resources.Load<TextAsset>("level01").text;
        var original = new Voyage(json);
        var game = new Voyage(json);
        HarborCompass.Extend(game);

        // 独立的旧场景不应被美术场景的扩展污染。
        Check(original.edges.Length == 7 && original.Preview("L") == null &&
              original.Preview("U") == null, "原版开局");
        Win(original, "R L L", false);
        Win(original, "R R R R L", true);
        Check(Follow(original, "R L R L R").outcome == "lost", "原版失败");

        var start = game.Current;
        Check(start.left == 5 && !game.CanUndo, "新图初始状态");
        for (int i = 0; i < Directions.Length; ++i)
        {
            float a = i * Mathf.PI / 4;
            string dir = Directions[i];
            Check(HarborCompass.Sector(new Vector2(Mathf.Sin(a), Mathf.Cos(a))*100) == dir,
                  "手势方向 " + dir);
            Check(game.Preview(dir) != null, "开局缺少方向 " + dir);
        }
        Check(game.Preview("X") == null && !game.Sail(game.Preview("X")) &&
              game.Current.Equals(start) && !game.CanUndo, "非法方向耗步");

        Win(game, "R L L", false);
        Win(game, "U D U", false);
        Win(game, "UR DL UL", false);
        Win(game, "R R R R L", true);
        Win(game, "U U U U U", true);
        foreach (string path in new[] { "U U U U", "R R R R" })
        {
            Turn end = Follow(game, path);
            Check(Quaternion.Angle(HarborCompass.Rotation(start.pose),
                                   HarborCompass.Rotation(end.pose)) < .1f, path + " 未恢复朝向");
        }

        // 同一完整快照的后续选择相同。逐条走完可达边并原路撤销，避免按路径指数重复。
        game.Reset();
        var seen = new HashSet<Turn>();
        var nodes = new HashSet<string>();
        int count = 0, rescued = 0, both = 0, lost = 0;
        void Explore()
        {
            Turn before = game.Current;
            if (!seen.Add(before)) return;
            nodes.Add(before.node);
            bool undo = game.CanUndo;
            bool won = before.passenger && before.node == "LIGHT";
            string expected = won ? "won" : before.left == 0 ? "lost" : "playing";
            Check(before.outcome == expected && before.left >= 0, "胜负优先级 " + before.node);
            if (won) { if (before.whale) ++both; else ++rescued; }
            else if (before.left == 0) ++lost;

            bool hasMove = false;
            foreach (string dir in Directions)
            {
                Route route = game.Preview(dir);
                Check(game.Preview(dir) == route && game.Current.Equals(before) &&
                      game.CanUndo == undo, "重复预览 " + dir);
                if (route == null) continue;
                hasMove = true;
                ++count;
                Check(expected == "playing" && route.from == before.node && route.pose == before.pose &&
                      route.move == dir && game.Sail(route), "非法航段 " + dir);
                Turn after = game.Current;
                Check(after.node == route.to && after.pose == route.nextPose &&
                      after.left == before.left - 1 && game.CanUndo, "航段结算 " + dir);
                Explore();
                game.Undo();
                Check(game.Current.Equals(before) && game.CanUndo == undo, "撤销 " + dir);
            }
            Check(hasMove == (expected == "playing"), "回合卡住或终局仍可操作 " + before.node);
        }
        Explore();
        foreach (string node in new[] { "PORT", "STATION", "BAY", "GATE", "BRIDGE", "LIGHT" })
            Check(nodes.Contains(node), "不可到达 " + node);
        Check(rescued > 0 && both > 0 && lost > 0 && game.Current.Equals(start) &&
              !game.CanUndo, "胜负覆盖或初始快照");
        Debug.Log($"COMPASS_OK states={seen.Count} transitions={count} nodes={nodes.Count} " +
                  $"rescued={rescued} both={both} lost={lost}");
    }
}
