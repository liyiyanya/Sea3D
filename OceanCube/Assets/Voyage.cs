using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class Route
{
    public string from, to, move, cue, @event;
    public int pose, nextPose;
}

[Serializable]
public struct Turn
{
    public string node, outcome;
    public int pose, left;
    public bool passenger, gate, whale;
}

[Serializable]
public class Voyage
{
    public Route[] edges;
    public Turn initial;
    public int moveBudget;
    public Turn Current { get; private set; }
    readonly Stack<Turn> history = new Stack<Turn>();
    public bool CanUndo => history.Count > 0;

    public Voyage(string json)
    {
        JsonUtility.FromJsonOverwrite(json, this);
        if (edges == null || initial.left != moveBudget) throw new ArgumentException("首关数据无效");
        var keys = new HashSet<string>();
        foreach (var e in edges)
            if (!keys.Add(e.from + e.pose + e.move) || (e.move != "R" && e.move != "L") ||
                e.nextPose != (e.pose + (e.move == "R" ? 1 : 3)) % 4)
                throw new ArgumentException("航线冲突 " + e.from);
        Reset();
    }

    public Route Preview(string move)
    {
        if (Current.outcome != "playing") return null;
        return Array.Find(edges, e => e.from == Current.node && e.pose == Current.pose && e.move == move);
    }

    public bool Sail(Route route)
    {
        if (route == null || Preview(route.move) != route) return false;
        var s = Current;
        history.Push(s);
        s.node = route.to;
        s.pose = route.nextPose;
        s.left--;
        if (route.@event == "board") s.passenger = true;
        if (route.@event == "release") s.gate = s.whale = true;
        if (s.node == "LIGHT" && s.passenger) s.outcome = "won";
        else if (s.left == 0) s.outcome = "lost";
        Current = s;
        return true;
    }

    public void Undo() { if (CanUndo) Current = history.Pop(); }
    public void Reset() { history.Clear(); Current = initial; }
}
