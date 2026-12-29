using Godot;
using System;
using System.Collections.Generic;
using static Godot.BaseButton;

public partial class UpgradeButton : Control
{
	[Export] private float _transitionDur = 0.2f;

	public Button Button;

	private StyleBoxFlat _tweenStylebox;
	private Dictionary<DrawMode, StyleBoxFlat> _styleBoxes = [];
	private Tween _tween;
	private Tween _syncTween;

	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
		CustomMinimumSize = new(0, Button.Size.Y);
		Button.Size = Size;

		GetChild(0).CallDeferred(Node.MethodName.Reparent, GetTree().Root);

		_tweenStylebox = Button.GetThemeStylebox("normal").Duplicate() as StyleBoxFlat;

		_styleBoxes[DrawMode.Normal] = Button.GetThemeStylebox("normal").Duplicate() as StyleBoxFlat;
		_styleBoxes[DrawMode.Hover] = Button.GetThemeStylebox("hover").Duplicate() as StyleBoxFlat;
		_styleBoxes[DrawMode.Pressed] = Button.GetThemeStylebox("pressed").Duplicate() as StyleBoxFlat;
		_styleBoxes[DrawMode.Disabled] = Button.GetThemeStylebox("disabled").Duplicate() as StyleBoxFlat;

		foreach (string stateName in new string[]{"normal", "hover", "pressed", "disabled"})
			Button.AddThemeStyleboxOverride(stateName, _tweenStylebox);

		Button.MouseEntered += OnMouseEntered;
		Button.MouseExited += OnMouseExited;
		Button.ButtonDown += OnButtonDown;
		Button.ButtonUp += OnButtonUp;
		Resized += OnResized;
	}

	public void DisableButton()
	{
		UpdateStyleBox(DrawMode.Disabled);
		Button.Disabled = true;

		// Play some animation??

		Reparent(GetTree().Root);
		foreach (UpgradeButton button in UpgradeManager.Instance.GetUpgradeButtons())
		{
			if (button == this)
				continue;
			button.SyncButtonY();
		}

		Button.Visible = false;
		Visible = false;
	}

	public void SyncButtonY()
	{
		if (_syncTween != null && _syncTween.IsValid())
			_syncTween.Kill();

		_syncTween = CreateTween().SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
		_syncTween.TweenProperty(Button, "global_position:y", GlobalPosition.Y, 0.1f);
	}

	private void OnResized()
	{
		Button.Size = Size;
		Button.GlobalPosition = new(GlobalPosition.X, Button.GlobalPosition.Y);
	}

	private void OnMouseEntered()
	{
		UpdateStyleBox(DrawMode.Hover);
	}

	private void OnMouseExited()
	{
		UpdateStyleBox(DrawMode.Normal);
	}

	private void OnButtonDown()
	{
		UpdateStyleBox(DrawMode.Pressed);
	}

	private void OnButtonUp()
	{
		UpdateStyleBox(DrawMode.Normal);
	}

	private void UpdateStyleBox(DrawMode state)
	{
		if (Button.Disabled)
			return;

		if (_tween != null && _tween.IsValid())
			_tween.Kill();

		_tween = CreateTween().SetParallel().SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
		StyleBoxFlat target = _styleBoxes[state];
		_tween.TweenProperty(_tweenStylebox, "bg_color", target.BgColor, _transitionDur);
		_tween.TweenProperty(_tweenStylebox, "skew", target.Skew, _transitionDur);
		_tween.TweenProperty(_tweenStylebox, "border_width_left", target.BorderWidthLeft, _transitionDur);
		_tween.TweenProperty(_tweenStylebox, "border_width_top", target.BorderWidthTop, _transitionDur);
		_tween.TweenProperty(_tweenStylebox, "border_width_right", target.BorderWidthRight, _transitionDur);
		_tween.TweenProperty(_tweenStylebox, "border_width_bottom", target.BorderWidthBottom, _transitionDur);
		_tween.TweenProperty(_tweenStylebox, "border_color", target.BorderColor, _transitionDur);
		_tween.TweenProperty(_tweenStylebox, "shadow_size", target.ShadowSize, _transitionDur);
		_tween.TweenProperty(_tweenStylebox, "shadow_offset", target.ShadowOffset, _transitionDur);
	}
}
