using UnityEngine;
using OceanCube.Gameplay;

// 首关美术场景的断桥样本。只供预览和对照，通关仍由 Voyage 决定。
public static class HarborBridge
{
    public const float WaterY = 0, Draft = .19f, AirDraft = .89f;
    public const float HalfWidth = .30f, Bottom = -1.20f, Top = .92f, CenterZ = 1.17f;
    public const float RestOffset = -.032f, Bob = .021f;
    public const float Roll = 2, Pitch = 1.9f;
    static readonly Vector3[] Opening = {
        new Vector3(-HalfWidth,Bottom,CenterZ), new Vector3(HalfWidth,Bottom,CenterZ),
        new Vector3(HalfWidth,Top,CenterZ), new Vector3(-HalfWidth,Top,CenterZ)
    };

    public static BridgePassage Trial(float waterY) => new BridgePassage(Opening,Draft,AirDraft,waterY);

    // 只有桥洞立起且船驶到桥下的航段标定过。采样下界不是河床。
    public static bool Approaches(Route route) =>
        route != null && route.to=="BRIDGE" && route.nextPose==0 &&
        (route.from=="STATION" || route.from=="GATE");

    public static PassageResult? Sample(Route route, float waterY=WaterY)
    {
        if (!Approaches(route)) return null;
        return PassageClearance.Evaluate(route.nextPose,Opening,waterY,Draft,AirDraft);
    }

    public static string Verdict(PassageBlockage flags)
    {
        switch (flags) {
            case PassageBlockage.None: return "预计可通过";
            case PassageBlockage.InsufficientDepth: return "水深不足";
            case PassageBlockage.InsufficientHeadroom: return "桥下过低";
            default: return "水浅且桥低";
        }
    }

    // 预览与船共用这条切线连续的路线。最后 0.95 单位沿桥洞中线直行。
    public static Vector3 Approach(Vector3 from, Vector3 to, float progress)
    {
        const float align = .68f;
        Vector3 entry = to - .95f*Vector3.forward;
        if(progress>=align) return Vector3.Lerp(entry,to,(progress-align)/(1-align));
        float u = Mathf.Clamp01(progress/align), v = 1-u;
        var control1 = from + (entry-from)*.44f;
        var control2 = entry - Vector3.forward*(.95f*align/(3*(1-align)));
        return v*v*v*from+3*v*v*u*control1+3*v*u*u*control2+u*u*u*entry;
    }

    // 断桥先分开，再下沉，最后在水下转动。函数只依赖角度，取消预览会原路返回。
    public static void Motion(float degrees, out float split, out float drop, out float twist)
    {
        float angle = Mathf.Abs(Mathf.DeltaAngle(0,degrees));
        float Phase(float first,float last) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(first,last,angle));
        split = .62f*Phase(0,17)*(1-Phase(48,69));
        drop = 2.04f*Phase(17,51);
        twist = Mathf.DeltaAngle(0,degrees)*Phase(55,90);
    }
}
