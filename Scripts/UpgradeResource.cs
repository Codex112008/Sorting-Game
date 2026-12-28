using Godot;
using Godot.Collections;
using System;

[Tool] [GlobalClass]
public partial class UpgradeResource : Resource
{
    [Export] private string _displayName = "";
    [Export] private string _toastStr = "";
    [Export] private Texture2D _icon = new PlaceholderTexture2D() { Size = Vector2.One * 40f };
    [Export] private StatResource _modifyingStat;
    [Export] private UpgradeType _upgradeType = UpgradeType.Multiplicative;
    [Export] private UpgradeType _costScalingType = UpgradeType.Multiplicative;
    [Export] private int _maxLevel = -1;
    [Export] private float _upgradePerLevel = 1f;
    [Export] private float _costPerPurchase = 1f;
    [Export] private float _baseCost = 1f;
    [Export] private Dictionary<UpgradeResource, int> _prerequisites = [];

    public string GetDisplayName()
    {
        return _displayName;
    }

    public Texture2D GetIcon()
    {
        return _icon;
    }

    public StatResource GetModifyingStat()
    {
        return _modifyingStat;
    }

    public bool IsMaxLevel(int currLevel)
    {
        return _maxLevel != -1 ? currLevel >= _maxLevel : false;
    }

    public float CalculateStatValue(float inputStatVal, int level)
    {
        if (level == 0)
            return inputStatVal;

        return _upgradeType switch // Multiplicative is broken fix later
        {
            UpgradeType.Additive => _modifyingStat.IsInverse() ? inputStatVal - (level * _upgradePerLevel) : inputStatVal + (level * _upgradePerLevel),
            UpgradeType.Multiplicative => _modifyingStat.IsInverse() ? inputStatVal / (level * _upgradePerLevel) : inputStatVal * (level * _upgradePerLevel),
            UpgradeType.Exponential => _modifyingStat.IsInverse() ? inputStatVal / Mathf.Pow(_upgradePerLevel, level) : inputStatVal * Mathf.Pow(_upgradePerLevel, level),
            _ => inputStatVal,
        };
    }

    public int CalculateUpgradeCost(int currTimesBought)
    {
        if (currTimesBought == 0)
            return Mathf.CeilToInt(_baseCost);

        return _upgradeType switch
        {
            UpgradeType.Additive => Mathf.CeilToInt(_baseCost + (currTimesBought * _costPerPurchase)),
            UpgradeType.Multiplicative => Mathf.CeilToInt(_baseCost * currTimesBought * _costPerPurchase),
            UpgradeType.Exponential => Mathf.CeilToInt(_baseCost * Mathf.Pow(_costPerPurchase, currTimesBought)),
            _ => -1, // Something went VERY wrong
        };
    }

    public bool ArePrerequisitesSatisfied()
    {
        if (_prerequisites.Count > 0)
        {
            foreach ((UpgradeResource upgrade, int levelReq) in _prerequisites)
            {
                if (UpgradeManager.Instance.GetUpgradeTimesBought(upgrade) < levelReq)
                    return false;
            }
        }
        return true;
    }
}

enum UpgradeType
{
    Additive,
    Multiplicative,
    Exponential
}