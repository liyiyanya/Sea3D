using System;
using System.Collections.Generic;
using OceanCube.Gameplay;
using UnityEngine;

// 对每一个可到达的出发状态，比较默认航行与四档试航。全程使用同一份八向航表和撤销栈。
public static class HarborTideCheck
{
    public static void Verify()
    {
        var game = new Voyage(Resources.Load<TextAsset>("level01").text);
        HarborCompass.Extend(game);
        var levels = new[] {
            (HarborBridge.Trial(.05f), PassageBlockage.InsufficientHeadroom),
            (HarborBridge.Trial(-1.04f), PassageBlockage.InsufficientDepth),
            (HarborBridge.Trial(0), PassageBlockage.None),
            (HarborBridge.Trial(.03f), PassageBlockage.None)
        };
        var visited = new HashSet<Turn>();
        var covered = new HashSet<Route>();
        int blocked = 0;

        void Explore()
        {
            Turn before = game.Current;
            if (!visited.Add(before) || before.outcome != "playing") return;
            foreach (var route in game.edges)
            {
                if (route.from != before.node || route.pose != before.pose) continue;
                covered.Add(route);
                string id = $"{route.from}/{route.pose}/{route.move} 余{before.left}步";
                var original = game.Inspect(route.move);
                var ticket = game.Preview(route.move);
                Check(ticket == route && original.CanSail && !original.Clearance.HasValue &&
                      game.Sail(ticket), id + " 默认规则");
                Turn after = game.Current;
                Explore();
                game.Undo();
                Check(game.Current.Equals(before), id + " 撤销栈被污染");

                foreach (var (trial, reason) in levels)
                {
                    game.Bridge = trial;
                    string context = $"{id} 水位{trial.WaterY}";
                    var option = game.Inspect(route.move);
                    bool entry = route.to == "BRIDGE";
                    bool allow = !entry || reason == PassageBlockage.None;
                    Check(option.Candidate == route && option.Clearance.HasValue == entry &&
                          Nullable.Equals(option.Clearance, HarborBridge.Sample(route, trial.WaterY)) &&
                          (!entry || option.Clearance.Value.Blockage == reason), context + " 测算");
                    Check(option.CanSail == allow && game.Preview(route.move) == (allow ? route : null) &&
                          game.Current.Equals(before), context + " 预览");

                    // 复用切换水位之前拿到的票，拒航不能扣步、开闸、放鲸或写历史。
                    Check(game.Sail(ticket) == allow, context + " 旧预览复核");
                    if (allow)
                    {
                        Check(game.Current.Equals(after), context + " 结算与默认航行不符");
                        game.Undo();
                    }
                    else ++blocked;
                    Check(game.Current.Equals(before), context + " 拒航或撤销后状态改变");
                }
                game.Bridge = null;
            }
        }

        Explore();
        int entries = Array.FindAll(game.edges, edge => edge.to == "BRIDGE").Length;
        Check(entries == 11 && covered.SetEquals(game.edges), "未覆盖完整八向航表");
        Check(!game.CanUndo && game.Current.Equals(game.initial), "未恢复到码头");
        Debug.Log($"TIDE_OK routes={covered.Count} entries={entries} levels={levels.Length} blocked={blocked}");
    }

    static void Check(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException("断桥试航 · " + message);
    }
}
