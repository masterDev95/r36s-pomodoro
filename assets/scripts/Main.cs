using Godot;
using static WheelsContainer;

public partial class Main : Control, InputManager.IController
{
	private const int DefaultDurationSeconds = 0;
	private const int DurationAdjustmentSeconds = 5;

	private int _durationSeconds = DefaultDurationSeconds;
	private double _remainingSeconds;

	private bool _isRunning = false;
	private bool _isStopped = true;

	private TimerCircle _timerCircle;
	private AudioStreamPlayer _endSound;
	private TextureRect _playPauseIcon;
	private WheelsContainer _wheelsController;
	private VBoxContainer _lrButtonsContainer;
	private Label _dpadUpLabel;
	private Label _dpadLeftLabel;
	private Label _dpadRightLabel;
	private Label _dpadDownLabel;
	private Label _aButtonLabel;
	private Label _bButtonLabel;
	private Label _xButtonLabel;
	private Label _yButtonLabel;
	private InputManager _inputManager;

	public override void _Ready()
	{
		_timerCircle = GetNode<TimerCircle>("MainLayout/TimerLayout/TimerCircle");
		_endSound = GetNode<AudioStreamPlayer>("EndSound");
		_wheelsController = GetNode<WheelsContainer>("MainLayout/WheelLayout/WheelsContainer");
		_playPauseIcon = GetNode<TextureRect>("MainLayout/TimerLayout/PlayPauseContainer/PlayPauseIcon");
		_lrButtonsContainer = GetNode<VBoxContainer>("MainLayout/TimerLayout/TimerControlButtons/LRButtonsContainer");
		_dpadUpLabel = GetNode<Label>("MainLayout/WheelLayout/WheelsControlButtons/DpadContainer/Line1/DpadUpLabel");
		_dpadLeftLabel = GetNode<Label>("MainLayout/WheelLayout/WheelsControlButtons/DpadContainer/Line2/DpadLeftLabel");
		_dpadRightLabel = GetNode<Label>("MainLayout/WheelLayout/WheelsControlButtons/DpadContainer/Line2/DpadRightLabel");
		_dpadDownLabel = GetNode<Label>("MainLayout/WheelLayout/WheelsControlButtons/DpadContainer/Line3/DpadDownLabel");
		_xButtonLabel = GetNode<Label>("MainLayout/TimerLayout/TimerControlButtons/CrossButtonsContainer/Line1/XButtonLabel");
		_aButtonLabel = GetNode<Label>("MainLayout/TimerLayout/TimerControlButtons/CrossButtonsContainer/Line2/AButtonLabel");
		_yButtonLabel = GetNode<Label>("MainLayout/TimerLayout/TimerControlButtons/CrossButtonsContainer/Line2/YButtonLabel");
		_bButtonLabel = GetNode<Label>("MainLayout/TimerLayout/TimerControlButtons/CrossButtonsContainer/Line3/BButtonLabel");

		_inputManager = new InputManager();
		_inputManager.SetController(this);
		AddChild(_inputManager);

		_remainingSeconds = _durationSeconds;

		ResetTimer();
	}

	public override void _Process(double delta)
	{
		UpdateTimer(delta);
	}

	// IController (InputManager.IController): react to the high-level intents produced by InputManager.
	// Main stays the single owner of timer state and display.

	public bool Toggle()
	{
		if (_durationSeconds <= 0)
			return false;

		_isStopped = false;
		SetRunningState(!_isRunning);
		return true;
	}

	public bool Reset()
	{
		if (_isRunning)
			return false;

		ResetTimer();
		return true;
	}

	public void SelectWheel(Wheel wheel)
	{
		_wheelsController.SetActiveWheel(wheel);
	}

	public bool AdjustDuration(InputManager.AdjustAction action)
	{
		// Duration adjustments are permitted only while the timer is stopped.
		if (!_isStopped)
			return false;

		int delta = ComputeDelta(action);

		_durationSeconds = (int)Mathf.Max(_remainingSeconds + delta, 0);

		// Round the duration to the nearest multiple of DurationAdjustmentSeconds
		_durationSeconds = (int)(Mathf.Round(_durationSeconds / (float)DurationAdjustmentSeconds) * DurationAdjustmentSeconds);

		ResetTimer();
		return true;
	}

	private int ComputeDelta(InputManager.AdjustAction action)
	{
		// Increase/Decrease always move by one 5-second step, regardless of the active wheel.
		if (action == InputManager.AdjustAction.Increase) return DurationAdjustmentSeconds;
		if (action == InputManager.AdjustAction.Decrease) return -DurationAdjustmentSeconds;

		return _wheelsController.ActiveWheel == Wheel.Minute ? ComputeMinuteDelta(action) : ComputeSecondDelta(action);
	}

	private int ComputeMinuteDelta(InputManager.AdjustAction action)
	{
		// Minute wheel steps by whole minutes, clamped at the 59-minute boundary.
		return action switch
		{
			InputManager.AdjustAction.Up => _durationSeconds < 59 * 60 ? 60 : -59 * 60,
			InputManager.AdjustAction.Down => _durationSeconds >= 60 ? -60 : 59 * 60,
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

	private void ResetTimer()
	{
		_isStopped = true;
		_remainingSeconds = _durationSeconds;
		UpdateDisplay();
	}

	private void SetRunningState(bool isRunning)
	{
		_isRunning = isRunning;

		if (!_isRunning)
			_playPauseIcon.Texture = GD.Load<Texture2D>("res://assets/icons/play.svg");
		else
			_playPauseIcon.Texture = GD.Load<Texture2D>("res://assets/icons/pause.svg");
	}

	private void UpdateTimer(double delta)
	{
		if (_isRunning)
		{
			_remainingSeconds -= delta;

			if (_remainingSeconds <= 0.0)
			{
				_remainingSeconds = 0.0;
				_isStopped = true;
				SetRunningState(false);
				if (_endSound.Stream != null)
					_endSound.Play();
			}
		}

		UpdateDisplay();
	}

	private void UpdateDisplay()
	{
		float progress = _durationSeconds > 0 ? (float)(_remainingSeconds / _durationSeconds) : 0.0f;
		int displayedSeconds = (int)Mathf.Ceil(_remainingSeconds);

		// Show or hide the wheels layout based on whether the timer is stopped
		_wheelsController.GetParent<VBoxContainer>().Visible = _isStopped;

		// Update the D-pad labels based on the active wheel
		if (_wheelsController.ActiveWheel == Wheel.Minute)
		{
			_dpadLeftLabel.Text = "";
			_dpadRightLabel.Text = "Sec";
			_dpadUpLabel.Text = $"+{DurationAdjustmentSeconds} Min";
			_dpadDownLabel.Text = $"-{DurationAdjustmentSeconds} Min";
		}
		else
		{
			_dpadLeftLabel.Text = "Min";
			_dpadRightLabel.Text = "";
			_dpadUpLabel.Text = $"+{DurationAdjustmentSeconds} Sec";
			_dpadDownLabel.Text = $"-{DurationAdjustmentSeconds} Sec";
		}

		if (_isRunning)
		{
			_aButtonLabel.Text = "Pause";
			_bButtonLabel.Text = "";
		}
		else
		{
			_aButtonLabel.Text = "Start";
			_bButtonLabel.Text = "Reset";
		}

		if (_isStopped)
		{
			_lrButtonsContainer.Visible = true;
			_aButtonLabel.Text = "Start";
			_bButtonLabel.Text = "";
		}
		else
		{
			_lrButtonsContainer.Visible = false;
		}

		_timerCircle.SetProgress(progress);
		_timerCircle.SetTime(displayedSeconds);
		_wheelsController.UpdateWheels((int)Mathf.Floor(_durationSeconds / 60), _durationSeconds % 60);
	}

}
