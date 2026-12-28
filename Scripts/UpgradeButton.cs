using Godot;
using System;
using System.Collections.Generic;

public partial class UpgradeButton : Button
{
	[Export] private float _transitionDur = 0.2f;

	private StyleBoxFlat _tweenStylebox;
	private Dictionary<DrawMode, StyleBoxFlat> _styleBoxes = [];
	private Tween _tween;

	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
		_tweenStylebox = GetThemeStylebox("normal").Duplicate() as StyleBoxFlat;

		_styleBoxes[DrawMode.Normal] = GetThemeStylebox("normal").Duplicate() as StyleBoxFlat;
		_styleBoxes[DrawMode.Hover] = GetThemeStylebox("hover").Duplicate() as StyleBoxFlat;
		_styleBoxes[DrawMode.Pressed] = GetThemeStylebox("pressed").Duplicate() as StyleBoxFlat;
		_styleBoxes[DrawMode.Disabled] = GetThemeStylebox("disabled").Duplicate() as StyleBoxFlat;

		foreach (string stateName in new string[]{"normal", "hover", "pressed", "disabled"})
			AddThemeStyleboxOverride(stateName, _tweenStylebox);

		MouseEntered += OnMouseEntered;
		MouseExited += OnMouseExited;
		ButtonDown += OnButtonDown;
		ButtonUp += OnButtonUp;
	}

	public void DisableButton()
	{
		UpdateStyleBox(DrawMode.Disabled);
		Disabled = true;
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
		if (Disabled)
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
