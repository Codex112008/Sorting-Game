using Godot;
using System.Collections.Generic;
using System.Threading.Tasks;

public partial class SortingController : Control
{
	private partial class Bar(float height, float xPos, Color color) : RefCounted
    {
		private float _height = height;
		private float _xPos = xPos;
		private Color _currentColor = color;
		private Tween _activeTween = null;

        public float GetHeight()
		{
			return _height;
		}

		public float GetXPos()
		{
			return _xPos;
		}

		public Color GetCurrentColor()
		{
			return _currentColor;
		}

		public void SetCurrentColor(Color newColor)
		{
			_currentColor = newColor;
		}

		public void TweenXPos(Node tweenParent, float finalXPos, float duration)
		{
			if (_activeTween != null && _activeTween.IsValid())
				_activeTween.Kill();

			_activeTween = tweenParent.CreateTween().SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.In);
			_activeTween.TweenProperty(this, nameof(_xPos), finalXPos, duration);
		}

		public async Task AwaitTween()
		{
			if (_activeTween != null && _activeTween.IsValid())
        		await ToSignal(_activeTween, Tween.SignalName.Finished);
		}

		public bool IsCurrentlyTweening()
		{
			if (_activeTween != null && _activeTween.IsValid() && _activeTween.IsRunning())
				return true;
			else
				return false;
		}
	}

	[Signal] public delegate void SortingCompleteEventHandler(int length);

	[Export] private Color _barDefaultColor = Colors.White;
	[Export] private Color _barCompareColor = Colors.Green;
	[Export] private Color _barSwapColor = Colors.Red;
	[Export] private Color _barSortedColor = Colors.Green;
	[Export] private float _barCompareDuration = 0.1f;
	[Export] private float _barSwapDuration = 0.1f;
	[Export] private float _barManualSwapDuration = 1f;
	[Export] private float _barSortedDuration = 0.03f;
	[Export] private int _initialBarCount = 3;
	[Export] private float _maxSeparator = 4f;
	[Export] private float _separatorPercentage = 0.15f;

	private List<Bar> _bars = [];
	private RandomNumberGenerator _rand = new();
	private bool _autoActive = false;
	private int _lastHoveredIdx;
	private List<int> _selectedIdxs = [];

	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
		SortingComplete += OnSortComplete;

		InitBars(_initialBarCount);
	}

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
		if (_autoActive)
			QueueRedraw();
		else if (GetHoveredBarIndex() is int idx && idx != -1)
		{
			if (_lastHoveredIdx != idx)
			{
				if (!_selectedIdxs.Contains(_lastHoveredIdx))
					ResetColor(_lastHoveredIdx);
				_lastHoveredIdx = idx;
			}

			if (!_selectedIdxs.Contains(_lastHoveredIdx))
				HighlightBar(idx, _barCompareColor);
		}

		if (!new Rect2(Vector2.Zero, Size).HasPoint(GetLocalMousePosition()))
		{
			ResetColor(_lastHoveredIdx);
		}
	}

    public override async void _GuiInput(InputEvent @event)
    {
        if (_autoActive)
			return;
		
		if (@event is InputEventMouseButton mouseButtonEvent && mouseButtonEvent.IsPressed() && _lastHoveredIdx != -1)
		{
			if (mouseButtonEvent.ButtonIndex == MouseButton.Left && !_selectedIdxs.Contains(_lastHoveredIdx))
			{
				_selectedIdxs.Add(_lastHoveredIdx);
				HighlightBar(_lastHoveredIdx, _barSwapColor);

				if (_selectedIdxs.Count == 2)
				{
					_autoActive = true;
					await SwapBars(_selectedIdxs[0], _selectedIdxs[1], true);
					_selectedIdxs.Clear();
					_autoActive = false;
				}
			}
			else if (mouseButtonEvent.ButtonIndex == MouseButton.Right && _selectedIdxs.Contains(_lastHoveredIdx))
			{
				_selectedIdxs.Remove(_lastHoveredIdx);
				ResetColor(_lastHoveredIdx);
			}
		}
    }

    public override void _Draw()
    {
        foreach (Bar bar in _bars)
			DrawRect(CalculateBarRect(bar), bar.GetCurrentColor());
    }

	private Rect2 CalculateBarRect(Bar bar)
	{
		float segmentWidth = Size.X / _bars.Count;
		float separatorWidth = Mathf.Clamp(segmentWidth * _separatorPercentage, 0f, _maxSeparator);
		float barWidth = segmentWidth - separatorWidth;

		float globalHeight = bar.GetHeight() * Size.Y;
		float globalXPos = bar.GetXPos() * Size.X;
		Vector2 rectPos = new(globalXPos + separatorWidth * 0.5f, Size.Y - globalHeight);
		Vector2 rectSize = new(barWidth, globalHeight);

		return new Rect2(rectPos, rectSize);
	}

	private void InitBars(int length)
	{
		_bars.Clear();

		for (int i = 0; i < length; i++)
		{
			float height = Mathf.Lerp(0f, 1f, (float)(i + 1) / length);
			_bars.Add(new Bar(height, (float)i / length, _barDefaultColor));
		}
		QueueRedraw();

		ShuffleBars();
	}

	private int GetHoveredBarIndex()
	{
		Vector2 mousePos = GetLocalMousePosition();

		for (int i = 0; i < _bars.Count; i++)
		{
			Rect2 barRect = CalculateBarRect(_bars[i]);
			if (barRect.GrowIndividual(0f, Size.Y - barRect.Size.Y, 0f, 0f).HasPoint(mousePos))
				return i;
		}

		return -1;
	}

	private void HighlightBars(int[] idxs, Color color)
	{
		foreach (int idx in idxs)
			_bars[idx].SetCurrentColor(color);
		QueueRedraw();
	}

	private void HighlightBar(int idx, Color color)
	{
		_bars[idx].SetCurrentColor(color);
		QueueRedraw();
	}

	private void ResetColors(int[] idxs)
	{
		HighlightBars(idxs, _barDefaultColor);
	}

	private void ResetColor(int idx)
	{
		HighlightBar(idx, _barDefaultColor);
	}

	private async void ShuffleBars()
	{
		if (_autoActive || _bars.Count <= 0)
			return;

		_autoActive = true;
		while (IsSorted())
		{
			for (int i = _bars.Count - 1; i > 0; i--)
			{
				int j = _rand.RandiRange(0, i);
				await SwapBars(i, j);
			}
		}
		_autoActive = false;
		QueueRedraw();
	}

	private async Task SwapBars(int idx1, int idx2, bool manual = false)
	{
		if (_bars[idx1].IsCurrentlyTweening() || _bars[idx2].IsCurrentlyTweening())
		{
			GD.PrintErr("One of these bars are already being animated!");
			return;
		}

		HighlightBars([idx1, idx2], _barSwapColor);

		float xPos1 = _bars[idx1].GetXPos();
		float xPos2 = _bars[idx2].GetXPos();

		_bars[idx1].TweenXPos(this, xPos2, manual ? _barManualSwapDuration : _barSwapDuration);
		_bars[idx2].TweenXPos(this, xPos1, manual ? _barManualSwapDuration : _barSwapDuration);

        (_bars[idx2], _bars[idx1]) = (_bars[idx1], _bars[idx2]);

		await Task.WhenAll(_bars[idx2].AwaitTween(), _bars[idx1].AwaitTween());

		ResetColors([idx2, idx1]);
		QueueRedraw();

		if (manual && IsSorted())
			EmitSignal(SignalName.SortingComplete, _bars.Count);
    }

	private async void OnSortComplete(int length)
	{
		foreach (Bar bar in _bars)
		{
			bar.SetCurrentColor(_barSortedColor);
			QueueRedraw();

			await ToSignal(GetTree().CreateTimer(_barSortedDuration), Timer.SignalName.Timeout);
		}

		await ToSignal(GetTree().CreateTimer(_barSortedDuration), Timer.SignalName.Timeout);

		_autoActive = false;
		InitBars(_bars.Count + 1);

		QueueRedraw();
	}

	private bool IsSorted()
	{
		float prevHeight = 0f;
		foreach (Bar bar in _bars)
		{
			float currHeight = bar.GetHeight();
			if (currHeight < prevHeight)
				return false;
			prevHeight = currHeight;
		}
		return true;
	}
}
