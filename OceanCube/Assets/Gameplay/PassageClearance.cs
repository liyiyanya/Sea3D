using System;
using System.Collections.Generic;
using UnityEngine;

namespace OceanCube.Gameplay
{
    [Flags]
    public enum PassageBlockage
    {
        None = 0,
        InsufficientDepth = 1,
        InsufficientHeadroom = 2
    }

    public readonly struct PassageResult
    {
        public float AvailableDepth { get; }
        public float AvailableHeadroom { get; }
        public PassageBlockage Blockage { get; }
        public bool CanPass => Blockage == PassageBlockage.None;

        internal PassageResult(float depth, float headroom, PassageBlockage blockage)
        {
            AvailableDepth = depth;
            AvailableHeadroom = headroom;
            Blockage = blockage;
        }
    }

    public static class PassageClearance
    {
        // 以场景单位计，只容忍尺寸运算的浮点舍入误差。
        const float Tolerance = 1e-6f;

        /// <summary>
        /// G01 假定矩形通道足够宽，顶点坐标相对于方块的旋转中心。
        /// 水面为世界 Y，结果只计截面内的水深和净高。调用不改变航行状态。
        /// </summary>
        public static PassageResult Evaluate(int pose, IReadOnlyList<Vector3> localVertices,
            float waterY, float draft, float heightAboveWater)
        {
            if (pose < 0 || pose > 3)
                throw new ArgumentOutOfRangeException(nameof(pose), "朝向必须为 0 到 3。");
            if (localVertices == null) throw new ArgumentNullException(nameof(localVertices));
            if (localVertices.Count < 3)
                throw new ArgumentException("通道截面至少需要三个顶点。", nameof(localVertices));
            if (!Finite(waterY)) throw new ArgumentOutOfRangeException(nameof(waterY));
            if (!Finite(draft) || draft < 0) throw new ArgumentOutOfRangeException(nameof(draft));
            if (!Finite(heightAboveWater) || heightAboveWater < 0)
                throw new ArgumentOutOfRangeException(nameof(heightAboveWater));

            float bottom = float.PositiveInfinity, top = float.NegativeInfinity;
            for (int i = 0; i < localVertices.Count; i++)
            {
                Vector3 v = localVertices[i];
                if (!Finite(v.x) || !Finite(v.y) || !Finite(v.z))
                    throw new ArgumentException($"截面顶点 {i} 含非有限坐标。", nameof(localVertices));

                // 绕 Z 旋转 -90° × pose，只求世界 Y 分量，避免累积旋转误差。
                float y = pose switch { 0 => v.y, 1 => -v.x, 2 => -v.y, _ => v.x };
                bottom = Mathf.Min(bottom, y);
                top = Mathf.Max(top, y);
            }

            if (top <= bottom)
                throw new ArgumentException("旋转后的截面没有高度。", nameof(localVertices));

            float surface = Mathf.Clamp(waterY, bottom, top);
            float depth = surface - bottom;
            float headroom = top - surface;
            var reason = PassageBlockage.None;
            if (waterY < bottom || depth + Tolerance < draft)
                reason |= PassageBlockage.InsufficientDepth;
            if (waterY > top || headroom + Tolerance < heightAboveWater)
                reason |= PassageBlockage.InsufficientHeadroom;
            return new PassageResult(depth, headroom, reason);
        }

        static bool Finite(float value) => !float.IsInfinity(value) && !float.IsNaN(value);
    }
}
