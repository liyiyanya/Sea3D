using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static OceanCube.Gameplay.PassageBlockage;

namespace OceanCube.Gameplay.Editor
{
    public static class BridgePassageTests
    {
        // 运行时 Route 不保存 id。只在编辑器内读取编号，避免依赖航段排列顺序。
        [Serializable] sealed class Edge : Route { public string id = ""; }
        [Serializable] sealed class Level { public Edge[] edges = Array.Empty<Edge>(); }

        // A03 ArtSource/Bridge.md：桥体复位、居中直行时的保守截面。下界不是实际河床。
        const float Draft = .19f, AirDraft = .89f;
        static readonly Vector3[] Opening =
        {
            new Vector3(-.30f, -1.20f, 1.17f), new Vector3(.30f, -1.20f, 1.17f),
            new Vector3(.30f, .92f, 1.17f), new Vector3(-.30f, .92f, 1.17f)
        };

        [MenuItem("一立方海/测试/G02 断桥通行报告")]
        public static void Verify()
        {
            var asset = Resources.Load<TextAsset>("level01");
            if (!asset) throw new InvalidOperationException("G02 缺少 Resources/level01");
            var level = JsonUtility.FromJson<Level>(asset.text);
            if (level?.edges == null) throw new InvalidOperationException("G02 首关缺少 edges");

            var remaining = new HashSet<string> { "E01", "E02", "E03", "E04", "E05", "E06", "E07" };
            foreach (var edge in level.edges)
            {
                if (edge == null || !remaining.Remove(edge.id))
                    throw new InvalidOperationException($"G02 航段编号缺失、重复或未知：{edge?.id}");

                string label = $"{edge.id} {edge.from}→{edge.to} 到达朝向={edge.nextPose}";
                if (edge.id != "E02" && edge.id != "E06")
                {
                    if (Sample(edge, 0).HasValue || edge.to == "BRIDGE")
                        throw new InvalidOperationException($"G02 {label} 应为非进桥航段且未配置");
                    Debug.Log($"G02 {label} 未配置");
                    continue;
                }

                bool correctStart = edge.id == "E02"
                    ? edge.from == "STATION" && edge.pose == 1 && edge.move == "L"
                    : edge.from == "GATE" && edge.pose == 3 && edge.move == "R";
                if (!correctStart || edge.to != "BRIDGE" || edge.nextPose != 0)
                    throw new InvalidOperationException($"G02 {label} 与 A03 进桥约定不符，起始朝向={edge.pose}，操作={edge.move}");

                // 只有第一行是首关实际水位，其余三行仅验证临界值和阻塞原因。
                Check(edge, label, 0f,     1.20f, .92f, None);
                Check(edge, label, .03f,   1.23f, .89f, None);
                Check(edge, label, .05f,   1.25f, .87f, InsufficientHeadroom);
                Check(edge, label, -1.04f, .16f, 1.96f, InsufficientDepth);
            }
            if (remaining.Count != 0)
                throw new InvalidOperationException("G02 缺少航段：" + string.Join(", ", remaining));
            Debug.Log("G02_OK 断桥 E02、E06 各 4 档水位通过检查，其他 5 段未配置");
        }

        // 与 A03 HarborBridge.Sample 的进桥条件对照。未配置时没有测量值。
        static PassageResult? Sample(Route edge, float waterY)
        {
            if (edge.to != "BRIDGE" || edge.nextPose != 0 ||
                (edge.from != "STATION" && edge.from != "GATE")) return null;

            return PassageClearance.Evaluate(edge.nextPose, Opening, waterY, Draft, AirDraft);
        }

        static void Check(Route edge, string label, float waterY, float depth, float headroom, PassageBlockage reason)
        {
            var result = Sample(edge, waterY)
                ?? throw new InvalidOperationException($"G02 {label} 应配置断桥样本");
            var cause = result.Blockage switch
            {
                None => "无",
                InsufficientDepth => "水深不足（搁浅）",
                InsufficientHeadroom => "桥下过低",
                _ => result.Blockage.ToString()
            };
            string report = FormattableString.Invariant(
                $"G02 {label} 水位={waterY:F2} 水深={result.AvailableDepth:F2} 净高={result.AvailableHeadroom:F2} 可通过={(result.CanPass ? "是" : "否")} 原因={cause}");
            Debug.Log(report);
            if (Math.Abs(result.AvailableDepth - depth) <= 1e-6f &&
                Math.Abs(result.AvailableHeadroom - headroom) <= 1e-6f &&
                result.Blockage == reason && result.CanPass == (reason == None)) return;
            throw new InvalidOperationException($"{report}，期望水深={depth} 净高={headroom} 原因={reason}");
        }
    }
}
