using System;
using UnityEngine;

namespace OceanCube.Gameplay
{
    // 配置只属于本次航行。未配置的航段沿用航线表，不产生虚假的净空读数。
    public sealed class BridgePassage
    {
        readonly Vector3[] opening;
        public float Draft { get; }
        public float HeightAboveWater { get; }
        public float WaterY { get; }

        public BridgePassage(Vector3[] localVertices, float draft, float heightAboveWater, float waterY)
        {
            // 复用 G01 校验参数。复制截面，防止外部修改顶点导致预览和确认不一致。
            PassageClearance.Evaluate(0, localVertices, waterY, draft, heightAboveWater);
            opening = (Vector3[])localVertices.Clone();
            Draft = draft;
            HeightAboveWater = heightAboveWater;
            WaterY = waterY;
        }

        public PassageResult? Measure(Route route)
        {
            // 八向航图含 24 个姿态，只有到达时已复位的进桥航段使用该截面。
            if (route == null || route.to != "BRIDGE" || route.nextPose != 0 ||
                (route.from != "STATION" && route.from != "GATE")) return null;

            return PassageClearance.Evaluate(route.nextPose, opening, WaterY, Draft, HeightAboveWater);
        }
    }

    public readonly struct PassagePreview
    {
        public Route Candidate { get; }
        public PassageResult? Clearance { get; }
        public bool CanSail => Candidate != null && (Clearance?.CanPass ?? true);

        internal PassagePreview(Route route, BridgePassage bridge)
        {
            Candidate = route;
            Clearance = bridge?.Measure(route);
        }

        public string Hint
        {
            get
            {
                if (Candidate == null) return "没有可用航道";
                if (!Clearance.HasValue) return "按航线表通行";
                return Clearance.Value.Blockage switch
                {
                    PassageBlockage.None => "断桥可通行",
                    PassageBlockage.InsufficientDepth => "水深不足，船会搁浅",
                    PassageBlockage.InsufficientHeadroom => "桥下过低，船顶无法通过",
                    _ => "水深和桥下净高均不足"
                };
            }
        }
    }
}
