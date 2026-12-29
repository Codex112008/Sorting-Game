using Godot;
using System;

public partial class MultButton : BaseButton
{
	private float _charge = 1f;
	private Timer _decayTimer = null;
	private Tween _tween = null;
	private RichTextLabel _comboLabel;

	public override void _Ready()
	{
		_comboLabel = GetChild<RichTextLabel>(1);
		_decayTimer = GetChild<Timer>(0);
		_decayTimer.Timeout += OnDecayTimerTimeout;
		Pressed += OnPressed;
	}

	public override void _Process(double delta)
	{
		if (_tween != null && _tween.IsValid())
			_comboLabel.Text = _charge + "x Mult";
	}

	private void OnDecayTimerTimeout()
	{
		if (_tween != null && _tween.IsValid())
			_tween.Kill();

		_tween = CreateTween().SetEase(Tween.EaseType.In).SetTrans(Tween.TransitionType.Cubic);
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
		_comboLabel.Text = _charge + "x Mult";
	}

	public float GetCharge()
	{
		return _charge;
	}
}
