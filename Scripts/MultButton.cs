using Godot;
using System;

public partial class MultButton : TextureButton
{
	private float _charge = 1f;
	private Timer _decayTimer = null;
	private Tween _tween = null;

    public override void _Ready()
    {
		_decayTimer = GetChild<Timer>(0);
		_decayTimer.Timeout += OnDecayTimerTimeout;
		Pressed += OnPressed;
    }

	private void OnDecayTimerTimeout()
	{
		if (_tween != null && _tween.IsValid())
			_tween.Kill();

		_tween = CreateTween();
		_tween.TweenProperty(this, (string)PropertyName._charge, 1f, UpgradeManager.Instance.CalculateStatValue(Stats.SpeedMultButtonDecayDuration));
	}

	private void OnPressed()
	{
		if (_tween != null && _tween.IsValid())
			_tween.Kill();
		
		AddCharge(UpgradeManager.Instance.CalculateStatValue(Stats.SpeedMultButtonMultPerPress));

		_decayTimer.WaitTime = UpgradeManager.Instance.CalculateStatValue(Stats.SpeedMultButtonDecayDelay);
		_decayTimer.Start();
	}

	private void AddCharge(float amount)
	{
		_charge = Mathf.Clamp(_charge + amount, 1f, UpgradeManager.Instance.CalculateStatValue(Stats.SpeedMultButtonMaxMultUpgrade));
	}

	public float GetCharge()
	{
		return _charge;
	}
}
