using Godot;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

public partial class SortingController : Control
{
	private partial class Bar(float height, float xPos, Color color) : RefCounted
    {
		private float _height = height;
		private float _xPos = xPos;
		private Color _currentColor = color;
		private Tween _activeTween = null;
		private Tween _colorTween = null;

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

		public void TweenColor(Node tweenParent, Color finalColor, float duration)
		{
			if (_colorTween != null && _colorTween.IsValid())
				_colorTween.Kill();

			_colorTween = tweenParent.CreateTween();
			_colorTween.TweenProperty(this, nameof(_currentColor), finalColor, duration);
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
	[Export] private float _shuffleDuration = 0.1f;
	[Export] private int _initialBarCount = 3;
	[Export] private float _maxSeparator = 4f;
	[Export] private float _separatorPercentage = 0.15f;

	private List<Bar> _bars = [];
	private RandomNumberGenerator _rand = new();
	private bool _autoActive = false;
	private int _lastHoveredIdx;
	private List<int> _selectedIdxs = [];
	private HashSet<int> _busyBars = [];

	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
		SortingComplete += OnSortComplete;

		InitBars(_initialBarCount);
	}

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
		QueueRedraw();
		
		if (GetHoveredBarIndex() is int idx && idx != -1)
		{
			if (_lastHoveredIdx != idx)
			{
				if (!_selectedIdxs.Contains(_lastHoveredIdx) && !_busyBars.Contains(_lastHoveredIdx))
					ResetColor(_lastHoveredIdx, 0.1f);
				_lastHoveredIdx = idx;
			}

			if (!_selectedIdxs.Contains(_lastHoveredIdx) && !_busyBars.Contains(_lastHoveredIdx))
				HighlightBar(_lastHoveredIdx, _barCompareColor, 0.1f);
		}
		else if (!new Rect2(Vector2.Zero, Size).HasPoint(GetLocalMousePosition()) && !_busyBars.Contains(_lastHoveredIdx))
		{
			ResetColor(_lastHoveredIdx, 0.1f);
		}

		if (_busyBars.Count > 0)
		{
			foreach (int baridx in _busyBars)
				_selectedIdxs.Remove(baridx);
		}
	}

    public override async void _GuiInput(InputEvent @event)
    {		
		if (@event is InputEventMouseButton mouseButtonEvent && mouseButtonEvent.IsPressed() && _lastHoveredIdx != -1)
		{
			if (mouseButtonEvent.ButtonIndex == MouseButton.Left && !_selectedIdxs.Contains(_lastHoveredIdx) && !_busyBars.Contains(_lastHoveredIdx))
			{
				_selectedIdxs.Add(_lastHoveredIdx);
				HighlightBar(_lastHoveredIdx, _barSwapColor, 0.01f);

				if (_selectedIdxs.Count == 2)
				{
					_autoActive = true;
					await SwapBars(_selectedIdxs[0], _selectedIdxs[1], UpgradeManager.Instance.CalculateStatValue(Stats.ManualSwapDuration));
					_selectedIdxs.Clear();
					_autoActive = false;
				}
			}
			else if (mouseButtonEvent.ButtonIndex == MouseButton.Right && _selectedIdxs.Contains(_lastHoveredIdx))
			{
				_selectedIdxs.Remove(_lastHoveredIdx);
				ResetColor(_lastHoveredIdx, 0.01f);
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

	private void HighlightBars(int[] idxs, Color color, float duration)
	{
		foreach (int idx in idxs)
			_bars[idx].TweenColor(this, color, duration);
		QueueRedraw();
	}

	private void HighlightBar(int idx, Color color, float duration)
	{
		_bars[idx].TweenColor(this, color, duration);
		QueueRedraw();
	}

	private void ResetColors(int[] idxs, float duration)
	{
		HighlightBars(idxs, _barDefaultColor, duration);
	}

	private void ResetColor(int idx, float duration)
	{
		HighlightBar(idx, _barDefaultColor, duration);
	}

	private async Task SwapBars(int idx1, int idx2, float forceDur = -1)
	{
		if (_bars[idx1].IsCurrentlyTweening() || _bars[idx2].IsCurrentlyTweening())
		{
			GD.PrintErr("One of these bars are already being animated!");
			return;
		}

		int[] idxs = [idx1, idx2];

		float manualDur = UpgradeManager.Instance.CalculateStatValue(Stats.ManualSwapDuration);
		float duration = UpgradeManager.Instance.CalculateStatValue(Stats.SwapDuration, true);
		if (forceDur > 0f)
			duration = forceDur;
		
		float colorDuration = duration * 0.05f;

		ReserveBars(idxs);
		HighlightBars(idxs, _barSwapColor, colorDuration);

		float xPos1 = _bars[idx1].GetXPos();
		float xPos2 = _bars[idx2].GetXPos();

		_bars[idx1].TweenXPos(this, xPos2, duration);
		_bars[idx2].TweenXPos(this, xPos1, duration);

        (_bars[idx2], _bars[idx1]) = (_bars[idx1], _bars[idx2]);

		await Task.WhenAll(_bars[idx2].AwaitTween(), _bars[idx1].AwaitTween());

		ResetColors(idxs, colorDuration);
		QueueRedraw();
		UnreserveBars(idxs);

		if (duration == manualDur && IsSorted())
			EmitSignal(SignalName.SortingComplete, _bars.Count);
    }

	private async void OnSortComplete(int length)
	{
		_autoActive = true;

		int[] allBarsIdx = [.. Enumerable.Range(0, _bars.Count)];
		ReserveBars(allBarsIdx);
		foreach (Bar bar in _bars)
		{
			bar.TweenColor(this, _barSortedColor, 0.01f);
			QueueRedraw();

			await ToSignal(GetTree().CreateTimer(UpgradeManager.Instance.CalculateStatValue(Stats.SortCompleteCheckerDuration, true)), Timer.SignalName.Timeout);
		}

		await ToSignal(GetTree().CreateTimer(UpgradeManager.Instance.CalculateStatValue(Stats.SortCompleteCheckerDuration, true)), Timer.SignalName.Timeout);

		UnreserveBars(allBarsIdx);

		_autoActive = false;
		InitBars(_bars.Count + 1);

		UpgradeManager.Instance.AddMoney((int)UpgradeManager.Instance.CalculateStatValue(Stats.MoneyOnSort));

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

	private void ReserveBars(int[] idxs)
	{
		if (idxs.Any(_busyBars.Contains))
			return;
		
		foreach (int idx in idxs)
			_busyBars.Add(idx);
	}

	private void UnreserveBars(int[] idxs)
	{
		if (!idxs.Any(_busyBars.Contains))
			return;
		
		foreach (int idx in idxs)
			_busyBars.Remove(idx);
	}
}
