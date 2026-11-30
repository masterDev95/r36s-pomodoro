using Godot;
using static WheelsContainer;

public partial class Main : Control
{
	private TimerCircle _timerCircle;
	private TextureRect _playPauseIcon;
	private Texture2D _playTexture;
	private Texture2D _pauseTexture;
	private WheelsContainer _wheelsController;
	private VBoxContainer _lrButtonsContainer;
	private Label _dpadUpLabel;
	private Label _dpadLeftLabel;
	private Label _dpadRightLabel;
	private Label _dpadDownLabel;
	private Label _aButtonLabel;
	private Label _bButtonLabel;
	private InputManager _inputManager;
	private TimerManager _timerManager;
	private int _lastDisplayedDurationSeconds = -1;

	public override void _Ready()
	{
		_timerCircle = GetNode<TimerCircle>("MainLayout/TimerLayout/TimerCircle");
		AudioStreamPlayer endSound = GetNode<AudioStreamPlayer>("EndSound");
		_wheelsController = GetNode<WheelsContainer>("MainLayout/WheelLayout/WheelsContainer");
		_playPauseIcon = GetNode<TextureRect>("MainLayout/TimerLayout/PlayPauseContainer/PlayPauseIcon");
		_playTexture = GD.Load<Texture2D>("res://assets/icons/play.svg");
		_pauseTexture = GD.Load<Texture2D>("res://assets/icons/pause.svg");
		_lrButtonsContainer = GetNode<VBoxContainer>("MainLayout/TimerLayout/TimerControlButtons/LRButtonsContainer");
		_dpadUpLabel = GetNode<Label>("MainLayout/WheelLayout/WheelsControlButtons/DpadContainer/Line1/DpadUpLabel");
		_dpadLeftLabel = GetNode<Label>("MainLayout/WheelLayout/WheelsControlButtons/DpadContainer/Line2/DpadLeftLabel");
		_dpadRightLabel = GetNode<Label>("MainLayout/WheelLayout/WheelsControlButtons/DpadContainer/Line2/DpadRightLabel");
		_dpadDownLabel = GetNode<Label>("MainLayout/WheelLayout/WheelsControlButtons/DpadContainer/Line3/DpadDownLabel");
		_aButtonLabel = GetNode<Label>("MainLayout/TimerLayout/TimerControlButtons/CrossButtonsContainer/Line2/AButtonLabel");
		_bButtonLabel = GetNode<Label>("MainLayout/TimerLayout/TimerControlButtons/CrossButtonsContainer/Line3/BButtonLabel");

		_timerManager = new TimerManager(_wheelsController, endSound);
		_inputManager = new InputManager();
		_inputManager.SetController(_timerManager);
		AddChild(_inputManager);

		UpdateDisplay();
	}

	public override void _Process(double delta)
	{
		_timerManager.UpdateTimer(delta);
		UpdateDisplay();
	}

	private void UpdateDisplay()
	{
		UpdateTimerCircle();
		UpdatePlayPauseIcon();
		UpdateWheelLayout();
		UpdateControlLabels();
	}

	private void UpdateTimerCircle()
	{
		float progress = _timerManager.DurationSeconds > 0 ? (float)(_timerManager.RemainingSeconds / _timerManager.DurationSeconds) : 0.0f;
		int displayedSeconds = (int)Mathf.Ceil(_timerManager.RemainingSeconds);

		_timerCircle.SetProgress(progress);
		_timerCircle.SetTime(displayedSeconds);
	}

	private void UpdatePlayPauseIcon()
	{
		// Reflect the running state on the play/pause icon: pause while counting down, play otherwise.
		Texture2D texture = _timerManager.IsRunning ? _pauseTexture : _playTexture;
		if (_playPauseIcon.Texture != texture)
			_playPauseIcon.Texture = texture;
	}

	private void UpdateWheelLayout()
	{
		// Show or hide the wheels layout based on whether the timer is stopped
		SetVisibility(_wheelsController.GetParent<VBoxContainer>(), _timerManager.IsStopped);

		// Update the D-pad labels based on the active wheel
		if (_wheelsController.ActiveWheel == Wheel.Minute)
		{
			SetText(_dpadLeftLabel, "");
			SetText(_dpadRightLabel, "Sec");
			SetText(_dpadUpLabel, $"+{TimerManager.DurationAdjustmentSeconds} Min");
			SetText(_dpadDownLabel, $"-{TimerManager.DurationAdjustmentSeconds} Min");
		}
		else
		{
			SetText(_dpadLeftLabel, "Min");
			SetText(_dpadRightLabel, "");
			SetText(_dpadUpLabel, $"+{TimerManager.DurationAdjustmentSeconds} Sec");
			SetText(_dpadDownLabel, $"-{TimerManager.DurationAdjustmentSeconds} Sec");
		}

		int durationSeconds = _timerManager.DurationSeconds;
		if (_lastDisplayedDurationSeconds != durationSeconds)
		{
			_wheelsController.UpdateWheels(durationSeconds / 60, durationSeconds % 60);
			_lastDisplayedDurationSeconds = durationSeconds;
		}
	}

	private void UpdateControlLabels()
	{
		if (_timerManager.IsRunning)
		{
			SetText(_aButtonLabel, "Pause");
			SetText(_bButtonLabel, "");
		}
		else
		{
			SetText(_aButtonLabel, "Start");
			SetText(_bButtonLabel, "Reset");
		}

		if (_timerManager.IsStopped)
		{
			SetVisibility(_lrButtonsContainer, true);
			SetText(_aButtonLabel, "Start");
			SetText(_bButtonLabel, "");
		}
		else
		{
			SetVisibility(_lrButtonsContainer, false);
		}
	}

	private static void SetText(Label label, string text)
	{
		if (label.Text != text)
			label.Text = text;
	}

	private static void SetVisibility(CanvasItem item, bool visible)
	{
		if (item.Visible != visible)
			item.Visible = visible;
	}
}
