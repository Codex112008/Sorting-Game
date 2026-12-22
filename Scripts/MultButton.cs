using Godot;
using System;

public partial class MultButton : TextureButton
{

	private float _charge = 1f;

    public override void _Ready()
    {
        Timer decrementTimer = GetChild<Timer>(0);
		decrementTimer.Timeout += () => AddCharge(-0.5f);
		Pressed += () => AddCharge(1f);
    }

	public void AddCharge(float amount)
	{
		_charge = Mathf.Clamp(_charge + amount, 1f, UpgradeManager.Instance.GetMaxButtonSortSpeedMult());
	}
}
