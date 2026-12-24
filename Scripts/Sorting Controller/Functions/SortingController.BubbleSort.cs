using Godot;

public partial class SortingController : Control
{
	public async void BubbleSort()
	{
		if (_autoActive || _bars.Count <= 0)
			return;

		_autoActive = true;
		int n = _bars.Count;
		bool swapped;
		for (int i = 0; i < n - 1; i++)
		{
			swapped = false;
			for (int j = 0; j < n - i - 1; j++)
			{
				int[] comparands = [j, j + 1];
				float compareDur = UpgradeManager.Instance.CalculateStatValue(Stats.CompareDuration, true);

				ReserveBars(comparands);

				HighlightBars(comparands, _barCompareColor, compareDur * 0.05f);

				await ToSignal(GetTree().CreateTimer(compareDur), Timer.SignalName.Timeout);

				if (_bars[j].GetHeight() > _bars[j + 1].GetHeight())
				{
					await SwapBars(j, j + 1);
					swapped = true;
				}
				else
					ResetColors(comparands, compareDur * 0.05f);

				UnreserveBars(comparands);
			}
			
			if (swapped == false)
				break;
		}
		
		if (IsSorted())
			EmitSignal(SignalName.SortingComplete, _bars.Count);
		else
			GD.PrintErr("Bubble sort went wrong!!");
	}
}
