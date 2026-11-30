using Godot;
using static WheelsContainer;

public class TimerHud
{
	private readonly TimerCircle _timerCircle;
	private readonly TextureRect _playPauseIcon;
	private readonly Texture2D _playTexture;
	private readonly Texture2D _pauseTexture;
	private readonly WheelsContainer _wheelsController;
	private readonly VBoxContainer _lrButtonsContainer;
	private readonly Label _dpadUpLabel;
	private readonly Label _dpadLeftLabel;
	private readonly Label _dpadRightLabel;
	private readonly Label _dpadDownLabel;
	private readonly Label _aButtonLabel;
	private readonly Label _bButtonLabel;
	private int _lastDisplayedDurationSeconds = -1;

	public TimerHud(Control root, WheelsContainer wheelsController)
	{
		_timerCircle = root.GetNode<TimerCircle>("MainLayout/TimerLayout/TimerCircle");
		_playPauseIcon = root.GetNode<TextureRect>("MainLayout/TimerLayout/PlayPauseContainer/PlayPauseIcon");
		_playTexture = GD.Load<Texture2D>("res://assets/icons/play.svg");
		_pauseTexture = GD.Load<Texture2D>("res://assets/icons/pause.svg");
		_wheelsController = wheelsController;
		_lrButtonsContainer = root.GetNode<VBoxContainer>("MainLayout/TimerLayout/TimerControlButtons/LRButtonsContainer");
		_dpadUpLabel = root.GetNode<Label>("MainLayout/WheelLayout/WheelsControlButtons/DpadContainer/Line1/DpadUpLabel");
		_dpadLeftLabel = root.GetNode<Label>("MainLayout/WheelLayout/WheelsControlButtons/DpadContainer/Line2/DpadLeftLabel");
		_dpadRightLabel = root.GetNode<Label>("MainLayout/WheelLayout/WheelsControlButtons/DpadContainer/Line2/DpadRightLabel");
		_dpadDownLabel = root.GetNode<Label>("MainLayout/WheelLayout/WheelsControlButtons/DpadContainer/Line3/DpadDownLabel");
		_aButtonLabel = root.GetNode<Label>("MainLayout/TimerLayout/TimerControlButtons/CrossButtonsContainer/Line2/AButtonLabel");
		_bButtonLabel = root.GetNode<Label>("MainLayout/TimerLayout/TimerControlButtons/CrossButtonsContainer/Line3/BButtonLabel");
	}

	public void Update(TimerManager timerManager)
	{
		UpdateTimerCircle(timerManager);
		UpdatePlayPauseIcon(timerManager);
		UpdateWheelLayout(timerManager);
		UpdateControlLabels(timerManager);
	}

	private void UpdateTimerCircle(TimerManager timerManager)
	{
		float progress = timerManager.DurationSeconds > 0
			? (float)(timerManager.RemainingSeconds / timerManager.DurationSeconds)
			: 0.0f;
		int displayedSeconds = (int)Mathf.Ceil(timerManager.RemainingSeconds);

		_timerCircle.SetProgress(progress);
		_timerCircle.SetTime(displayedSeconds);
	}

	private void UpdatePlayPauseIcon(TimerManager timerManager)
	{
		Texture2D texture = timerManager.IsRunning ? _pauseTexture : _playTexture;
		if (_playPauseIcon.Texture != texture)
			_playPauseIcon.Texture = texture;
	}

	private void UpdateWheelLayout(TimerManager timerManager)
	{
		SetVisibility(_wheelsController.GetParent<VBoxContainer>(), timerManager.IsStopped);

		switch (_wheelsController.ActiveWheel)
		{
			case Wheel.Hour:
				SetText(_dpadLeftLabel, "");
				SetText(_dpadRightLabel, "Min");
				SetAdjustmentLabels("1 Hr");
				break;
			case Wheel.Minute:
				SetText(_dpadLeftLabel, "Hours");
				SetText(_dpadRightLabel, "Sec");
				SetAdjustmentLabels("1 Min");
				break;
			default:
				SetText(_dpadLeftLabel, "Min");
				SetText(_dpadRightLabel, "");
				SetAdjustmentLabels($"{TimerManager.DurationAdjustmentSeconds} Sec");
				break;
		}

		int durationSeconds = timerManager.DurationSeconds;
		if (_lastDisplayedDurationSeconds != durationSeconds)
		{
			_wheelsController.UpdateWheels(durationSeconds / 3600, durationSeconds / 60 % 60, durationSeconds % 60);
			_lastDisplayedDurationSeconds = durationSeconds;
		}
	}

	private void SetAdjustmentLabels(string adjustment)
	{
		SetText(_dpadUpLabel, $"+{adjustment}");
		SetText(_dpadDownLabel, $"-{adjustment}");
	}

	private void UpdateControlLabels(TimerManager timerManager)
	{
		if (timerManager.IsRunning)
		{
			SetText(_aButtonLabel, "Pause");
			SetText(_bButtonLabel, "");
		}
		else
		{
			SetText(_aButtonLabel, "Start");
			SetText(_bButtonLabel, "Reset");
		}

		if (timerManager.IsStopped)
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
