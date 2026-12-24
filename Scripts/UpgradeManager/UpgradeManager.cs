using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

public partial class UpgradeManager : Container
{
	public static UpgradeManager Instance;

	[Signal] public delegate void UpgradeBoughtEventHandler(UpgradeResource upgrade);

	[Export] private RichTextLabel _moneyLabel;
	[Export] private MultButton _comboButton;
	[Export] private PackedScene _upgradeButtonScene;
	[Export] private Container _upgradeButtonContainer;

	private int _displayMoney = 0;
	private float _displayMoneySmoothSpeedMult = 1f;
	private int _currentMoney = 0;
	private readonly Dictionary<UpgradeResource, int[]> _upgrades = []; // int[] => [0]: effective level, [1]: times bought
	private readonly Dictionary<UpgradeResource, Button> _upgradeButtons = [];
	private Tween _tween = null;
	private bool _unlockedAutoSort = false;

	public override void _EnterTree()
	{
		Instance = this;

		PropertyInfo[] upgradesProperties = typeof(Upgrades).GetProperties(BindingFlags.Public | BindingFlags.Static);
		foreach (PropertyInfo property in upgradesProperties)
			_upgrades.Add((UpgradeResource)property.GetValue(null), [0, 0]);
	}

    // Called when the node enters the scene tree for the first time.
    public override void _Ready()
    {
        _currentMoney = 0;
		_displayMoney = _currentMoney;

		foreach (UpgradeResource upgrade in _upgrades.Keys)
		{
			if (upgrade.ArePrerequisitesSatisfied())
				CreateUpgradeButton(upgrade);
		}
    }

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
		string moneyLabelText = "$" + _displayMoney;
		if (_moneyLabel.Text != moneyLabelText)
			_moneyLabel.Text = moneyLabelText;
	}

	public bool CanAutoSort()
	{
		return _unlockedAutoSort;
	}

	public float CalculateStatValue(StatResource stat, bool applyCombo = false)
	{
		if (stat == null)
			return -1;

		float statVal = stat.GetBaseVal();
		foreach ((UpgradeResource upgrade, int[] level) in _upgrades)
		{
			if (upgrade.GetModifyingStat() == stat)
				statVal = upgrade.CalculateStatValue(statVal, level[0]);
		}

		if (applyCombo)
			statVal /= _comboButton.GetCharge();

		return statVal;
	}

	public void BuyUpgrade(UpgradeResource upgrade)
	{
		int timesBought = _upgrades[upgrade][1];
		int upgradeCost = upgrade.CalculateUpgradeCost(timesBought);
		if (_currentMoney < upgradeCost)
		{
			GD.Print("Not enough money to buy " + upgrade.GetDisplayName() + " level " + (timesBought + 1) +  "!!!");
			return;
		}

		AddMoney(-upgradeCost);
		_upgrades[upgrade][0]++;
		_upgrades[upgrade][1]++;

		CheckMaxedUpgrades();

		if (upgrade.IsMaxLevel(_upgrades[upgrade][1]))
			_upgradeButtons[upgrade].Disabled = true;
		_upgradeButtons[upgrade].Text = upgrade.GetDisplayName() + " - $" + upgrade.CalculateUpgradeCost(GetUpgradeTimesBought(upgrade)) + " (" + CalculateStatValue(upgrade.GetModifyingStat()) + ")";

		EmitSignal(SignalName.UpgradeBought, upgrade);

		foreach (UpgradeResource upgradeResource in _upgrades.Keys)
		{
			if (_upgradeButtons.ContainsKey(upgradeResource))
				continue;
			
			if (upgradeResource.ArePrerequisitesSatisfied())
				CreateUpgradeButton(upgradeResource);
		}
	}

	public int GetUpgradeTimesBought(UpgradeResource upgrade)
	{
		return _upgrades[upgrade][1];
	}

	public void AddMoney(int amount)
	{
		_currentMoney += amount;

		if (_tween != null && _tween.IsValid())
		{
			_tween.Kill();
			_displayMoneySmoothSpeedMult *= 0.9f;
		}
		else
			_displayMoneySmoothSpeedMult = 1f;

		_tween = CreateTween();
		_tween.TweenProperty(this, (string)PropertyName._displayMoney, _currentMoney, 0.7f * _displayMoneySmoothSpeedMult);
	}

	private void CreateUpgradeButton(UpgradeResource upgrade)
	{
		foreach (Node child in _upgradeButtonContainer.GetChildren())
		{
			if (child is Button button && button.Text == upgrade.GetDisplayName())
			{
				GD.PrintErr("Button for " + button.Text + " already exists!");
				return;
			}
		}

		Button upgradeButton = _upgradeButtonScene.Instantiate<Button>();
		upgradeButton.Icon = upgrade.GetIcon();
		upgradeButton.Text = upgrade.GetDisplayName() + " - $" + upgrade.CalculateUpgradeCost(GetUpgradeTimesBought(upgrade)) + " (" + CalculateStatValue(upgrade.GetModifyingStat()) + ")";
		upgradeButton.Pressed += () => BuyUpgrade(upgrade);
		_upgradeButtonContainer.AddChild(upgradeButton);

		_upgradeButtons.TryAdd(upgrade, upgradeButton);
	}

	private void CheckMaxedUpgrades()
	{
		foreach (UpgradeResource upgrade in _upgrades.Keys.Where(upgrade => upgrade.IsMaxLevel(_upgrades[upgrade][1])))
		{
			if (upgrade.GetDisplayName() == Upgrades.UnlockAutoSortUpgrade.GetDisplayName())
				_unlockedAutoSort = true;
		}
	}
}
