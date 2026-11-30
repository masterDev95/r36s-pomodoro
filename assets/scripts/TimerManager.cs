using Godot;
using static WheelsContainer;

/// <summary>
/// Owns the timer state machine and its behaviour so that Main can stay focused on scene coordination
/// and rendering instead of tracking time itself. It implements the controller contract from
/// InputManager so raw input events are turned into high-level timer actions.
/// </summary>
public class TimerManager : InputManager.IController
{
	// Initial duration before a value is chosen; the timer starts stopped with nothing left to count down.
	private const int DefaultDurationSeconds = 1500;

	// Duration adjustments snap to this grid so values stay on clean, predictable boundaries (5 seconds).
	// Shared with the display layer so label text always reflects the adjustment step.
	public const int DurationAdjustmentSeconds = 5;
	private const int MaxDurationSeconds = 99 * 60 * 60 + 59 * 60 + 55;

	private WheelsContainer _wheelsController;
	private AudioStreamPlayer _endSound;

	private int _durationSeconds = DefaultDurationSeconds;
	private double _remainingSeconds = DefaultDurationSeconds;

	private bool _isRunning = false;
	private bool _isStopped = true;

	/// <summary>Full duration currently selected, in seconds.</summary>
	public int DurationSeconds => _durationSeconds;

	/// <summary>Time left to count down before the timer stops on its own.</summary>
	public double RemainingSeconds => _remainingSeconds;

	/// <summary>Whether the countdown is actively running.</summary>
	public bool IsRunning => _isRunning;

	/// <summary>Whether the timer is stopped (either idle or paused).</summary>
	public bool IsStopped => _isStopped;

	/// <summary>
	/// Creates a timer controller for the supplied wheel and completion-sound dependencies.
	/// </summary>
	/// <param name="wheelsController">Wheel container used for active-wheel selection.</param>
	/// <param name="endSound">Player used to play the completion sound.</param>
	public TimerManager(WheelsContainer wheelsController, AudioStreamPlayer endSound)
	{
		// Only dependency needed by the timer logic: wheel-aware duration adjustments read and set the active
		// wheel here. Everything else (icons, labels, progress arc) is presentation owned by Main.
		_wheelsController = wheelsController;
		_endSound = endSound;
	}

	/// <summary>Starts or pauses the timer when it has a duration selected.</summary>
	/// <returns>True when the timer state changed; otherwise false.</returns>
	public bool Toggle()
	{
		if (_durationSeconds <= 0)
			return false;

		_isStopped = false;
		_isRunning = !_isRunning;
		return true;
	}

	/// <summary>Restores the remaining time to the selected duration while stopped.</summary>
	/// <returns>True when the timer was reset; otherwise false.</returns>
	public bool Reset()
	{
		if (_isRunning)
			return false;

		_remainingSeconds = _durationSeconds;
		_isStopped = true;
		return true;
	}

	/// <summary>Selects the previous duration wheel, stopping at the first wheel.</summary>
	public void SelectPreviousWheel()
	{
		Wheel previousWheel = _wheelsController.ActiveWheel switch
		{
			Wheel.Second => Wheel.Minute,
			Wheel.Minute => Wheel.Hour,
			_ => Wheel.Hour
		};
		_wheelsController.SetActiveWheel(previousWheel);
	}

	/// <summary>Selects the next duration wheel, stopping at the last wheel.</summary>
	public void SelectNextWheel()
	{
		Wheel nextWheel = _wheelsController.ActiveWheel switch
		{
			Wheel.Hour => Wheel.Minute,
			Wheel.Minute => Wheel.Second,
			_ => Wheel.Second
		};
		_wheelsController.SetActiveWheel(nextWheel);
	}

	/// <summary>Applies a duration adjustment while the timer is stopped.</summary>
	/// <param name="action">Adjustment direction or wheel-aware action.</param>
	/// <returns>True when the duration changed; otherwise false.</returns>
	public bool AdjustDuration(InputManager.AdjustAction action)
	{
		// Duration adjustments are permitted only while the timer is stopped.
		if (!_isStopped)
			return false;

		int delta = ComputeDelta(action);

		_durationSeconds = Mathf.Clamp((int)(_remainingSeconds + delta), 0, MaxDurationSeconds);

		// Round the duration to the nearest multiple of DurationAdjustmentSeconds so it stays on a clean grid.
		_durationSeconds = (int)(Mathf.Round(_durationSeconds / (float)DurationAdjustmentSeconds) * DurationAdjustmentSeconds);

		_remainingSeconds = _durationSeconds;
		_isStopped = true;
		return true;
	}

	private int ComputeDelta(InputManager.AdjustAction action)
	{
		// Increase/Decrease always move by one 5-second step, regardless of the active wheel.
		if (action == InputManager.AdjustAction.Increase) return DurationAdjustmentSeconds;
		if (action == InputManager.AdjustAction.Decrease) return -DurationAdjustmentSeconds;

		return _wheelsController.ActiveWheel switch
		{
			Wheel.Hour => ComputeHourDelta(action),
			Wheel.Minute => ComputeMinuteDelta(action),
			_ => ComputeSecondDelta(action)
		};
	}

	private int ComputeHourDelta(InputManager.AdjustAction action)
	{
		int hours = _durationSeconds / 3600;
		return action switch
		{
			InputManager.AdjustAction.Up => hours < 99 ? 3600 : -99 * 3600,
			InputManager.AdjustAction.Down => hours > 0 ? -3600 : 99 * 3600,
			_ => 0
		};
	}

	private int ComputeMinuteDelta(InputManager.AdjustAction action)
	{
		// Minute wheel wraps within the selected hour.
		int minutes = _durationSeconds / 60 % 60;
		return action switch
		{
			InputManager.AdjustAction.Up => minutes < 59 ? 60 : -59 * 60,
			InputManager.AdjustAction.Down => minutes > 0 ? -60 : 59 * 60,
			_ => 0
		};
	}

	private int ComputeSecondDelta(InputManager.AdjustAction action)
	{
		// Second wheel steps by five seconds, clamped at the minute boundary.
		int seconds = _durationSeconds % 60;
		return action switch
		{
			InputManager.AdjustAction.Up => seconds < 60 - DurationAdjustmentSeconds ? DurationAdjustmentSeconds : -(60 - DurationAdjustmentSeconds),
			InputManager.AdjustAction.Down => seconds / DurationAdjustmentSeconds >= 1 ? -DurationAdjustmentSeconds : 60 - DurationAdjustmentSeconds,
			_ => 0
		};
	}

	/// <summary>Advances the countdown and plays the completion sound at zero.</summary>
	/// <param name="delta">Elapsed time since the previous frame, in seconds.</param>
	public void UpdateTimer(double delta)
	{
		if (_isRunning)
		{
			_remainingSeconds -= delta;

			if (_remainingSeconds <= 0.0)
			{
				_remainingSeconds = 0.0;
				_isStopped = true;
				_isRunning = false;
				if (_endSound.Stream != null)
					_endSound.Play();
			}
		}
	}
}
