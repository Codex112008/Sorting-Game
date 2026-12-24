using Godot;
using System;
using System.Diagnostics.CodeAnalysis;

[Tool] [GlobalClass]
public partial class StatResource : Resource
{
    [Export] private string _displayName = "";
    [Export] private float _baseValue = 1f;
    [Export] private bool _inverse = false;

    public float GetBaseVal()
    {
        return _baseValue;
    }

    public bool IsInverse()
    {
        return _inverse;
    }
}
