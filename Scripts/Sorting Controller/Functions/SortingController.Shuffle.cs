using Godot;

public partial class SortingController : Control
{
	private async void ShuffleBars()
	{
		if (_autoActive || _bars.Count <= 0)
			return;

		_autoActive = true;
		float _swapDuration = _shuffleDuration / _bars.Count;
		while (IsSorted())
		{
			for (int i = _bars.Count - 1; i > 0; i--)
			{
				int j = _rand.RandiRange(0, i);

				ReserveBars([i, j]);

				await SwapBars(i, j, _swapDuration);

				UnreserveBars([i, j]);
			}
		}
		_autoActive = false;
		QueueRedraw();

		if (UpgradeManager.Instance.CanAutoSort())
			BubbleSort();
	}
}
