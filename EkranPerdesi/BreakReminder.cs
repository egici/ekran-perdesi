using System;
using System.Windows.Forms;

namespace EkranPerdesi;

internal sealed class BreakReminder : IDisposable
{
	private const int IntervalMs = 1200000;

	private readonly Timer _timer = new Timer
	{
		Interval = 1200000
	};

	public bool Enabled
	{
		get
		{
			return _timer.Enabled;
		}
		set
		{
			_timer.Stop();
			if (value)
			{
				_timer.Start();
			}
		}
	}

	public event Action? ReminderDue;

	public BreakReminder()
	{
		_timer.Tick += (object? _, EventArgs _) =>
		{
			ReminderDue?.Invoke();
		};
	}

	public void Dispose()
	{
		_timer.Stop();
		_timer.Dispose();
	}
}
