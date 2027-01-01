using System;
using UnityEditor;
using UnityEngine;
using static OceanCube.Gameplay.PassageBlockage;

namespace OceanCube.Gameplay.Editor
{
    public static class PassageClearanceTests
    {
        [MenuItem("一立方海/测试/G01 航道净空")]
        public static void Verify()
        {
            var opening = Rectangle(-.25f, .25f);
            var original = (Vector3[])opening.Clone();

            // HANDOFF 的 7 种朝向与水位组合。
            Check(opening, 0, 0, .30f, .60f, None);
            Check(opening, 0, -.15f, .15f, .75f, InsufficientDepth);
            Check(opening, 0, .25f, .55f, .35f, InsufficientHeadroom);
            Check(opening, 1, 0, .25f, .25f, InsufficientHeadroom);
            Check(opening, 2, 0, .60f, .30f, InsufficientHeadroom);
            Check(opening, 3, 0, .25f, .25f, InsufficientHeadroom);
            Check(opening, 0, .20f, .50f, .40f, None);

            // 左右不对称的桥洞可以区分 -X 和 +X。
            var offset = Rectangle(-.10f, .60f);
            Check(offset, 1, 0, .60f, .10f, InsufficientHeadroom);
            Check(offset, 3, 0, .10f, .60f, InsufficientDepth);
            Check(opening, 1, .05f, .30f, .20f, InsufficientHeadroom);
            Check(opening, 1, -.10f, .15f, .35f, InsufficientDepth | InsufficientHeadroom);

            Check(opening, 0, -.10f, .20f, .70f, None);
            Check(opening, 0, -.1001f, .1999f, .7001f, InsufficientDepth);
            Check(opening, 0, .2001f, .5001f, .3999f, InsufficientHeadroom);
            Check(opening, 0, -.40f, 0, .90f, InsufficientDepth);
            Check(opening, 0, .70f, .90f, 0, InsufficientHeadroom);

            // 更换船型，同一截面会改变通行结果。
            Check(opening, 1, 0, .25f, .25f, None, .25f, .25f);
            Check(opening, 0, 0, .30f, .60f, InsufficientDepth, .31f, .10f);
            Check(opening, 0, 0, .30f, .60f, InsufficientHeadroom, .10f, .61f);

            var first = PassageClearance.Evaluate(0, opening, 0, .2f, .4f);
            int pose = 0;
            for (int turn = 1; turn <= 4; turn++)
            {
                pose = (pose + 1) % 4;
                var result = PassageClearance.Evaluate(pose, opening, 0, .2f, .4f);
                if (!result.Equals(PassageClearance.Evaluate(pose, opening, 0, .2f, .4f)))
                    throw new Exception($"G01 重复预览结果不同，朝向 {pose}");
                if (turn == 4 && !first.Equals(result))
                    throw new Exception("G01 右转四次后未恢复");
            }
            for (int i = 0; i < opening.Length; i++)
                if (!opening[i].Equals(original[i])) throw new Exception($"G01 改动了顶点 {i}");

            Reject("pose", () => PassageClearance.Evaluate(-1, opening, 0, .2f, .4f));
            Reject("pose", () => PassageClearance.Evaluate(4, opening, 0, .2f, .4f));
            Reject("localVertices", () => PassageClearance.Evaluate(0, null, 0, .2f, .4f));
            Reject("localVertices", () => PassageClearance.Evaluate(0, Array.Empty<Vector3>(), 0, .2f, .4f));
            Reject("localVertices", () => PassageClearance.Evaluate(1, Rectangle(0, 0), 0, .2f, .4f));
            Reject("localVertices", () => PassageClearance.Evaluate(0, Rectangle(float.NaN, 1), 0, .2f, .4f));
            Reject("waterY", () => PassageClearance.Evaluate(0, opening, float.PositiveInfinity, .2f, .4f));
            Reject("draft", () => PassageClearance.Evaluate(0, opening, 0, -.2f, .4f));
            Reject("heightAboveWater", () => PassageClearance.Evaluate(0, opening, 0, .2f, float.NaN));

            Debug.Log("G01_OK passage clearance");
        }

        static Vector3[] Rectangle(float left, float right) => new[]
        {
            new Vector3(left, -.30f, 1), new Vector3(right, -.30f, 1),
            new Vector3(right, .60f, 1), new Vector3(left, .60f, 1)
        };

        static void Check(Vector3[] vertices, int pose, float waterY,
            float depth, float headroom, PassageBlockage expected,
            float draft = .20f, float heightAboveWater = .40f)
        {
            var r = PassageClearance.Evaluate(pose, vertices, waterY, draft, heightAboveWater);
            if (Math.Abs(r.AvailableDepth - depth) <= 1e-6f &&
                Math.Abs(r.AvailableHeadroom - headroom) <= 1e-6f &&
                r.Blockage == expected && r.CanPass == (expected == None)) return;
            throw new Exception($"G01 pose={pose}, waterY={waterY}: " +
                $"expected ({depth}, {headroom}, {expected}), " +
                $"got ({r.AvailableDepth}, {r.AvailableHeadroom}, {r.Blockage}, pass={r.CanPass})");
        }

        static void Reject(string parameter, Action call)
        {
            try { call(); }
            catch (ArgumentException e) when (e.ParamName == parameter) { return; }
            throw new Exception($"G01 未明确拒绝错误参数 {parameter}");
        }
    }
}
