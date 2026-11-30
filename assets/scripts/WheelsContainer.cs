using Godot;

public partial class WheelsContainer : HBoxContainer
{
	public enum Wheel
	{
		Minute,
		Second
	}

	private const Wheel DefaultWheel = Wheel.Minute;
    private Wheel _activeWheel;

	// Minute wheel
	private Label _minutesTopLabel;
	private Label _minutesCenterLabel;
	private Label _minutesBottomLabel;
	private TextureRect _minutesChevronUp;
	private TextureRect _minutesChevronDown;

	// Second wheel
	private Label _secondsTopLabel;
	private Label _secondsCenterLabel;
	private Label _secondsBottomLabel;
	private TextureRect _secondsChevronUp;
	private TextureRect _secondsChevronDown;

	public Wheel ActiveWheel
	{
		get => _activeWheel;
		private set => _activeWheel = value;
	}

	public override void _Ready()
	{
		// Minute wheel
		_minutesTopLabel = GetNode<Label>("MinuteWheel/TopLabel");
		_minutesCenterLabel = GetNode<Label>("MinuteWheel/CenterLabel");
		_minutesBottomLabel = GetNode<Label>("MinuteWheel/BottomLabel");
		_minutesChevronUp = GetNode<TextureRect>("MinuteWheel/ChevronUp");
		_minutesChevronDown = GetNode<TextureRect>("MinuteWheel/ChevronDown");

		// Second wheel
		_secondsTopLabel = GetNode<Label>("SecondWheel/TopLabel");
		_secondsCenterLabel = GetNode<Label>("SecondWheel/CenterLabel");
		_secondsBottomLabel = GetNode<Label>("SecondWheel/BottomLabel");
		_secondsChevronUp = GetNode<TextureRect>("SecondWheel/ChevronUp");
		_secondsChevronDown = GetNode<TextureRect>("SecondWheel/ChevronDown");

		// Set the default active wheel
		SetActiveWheel(DefaultWheel);
	}

	public void SetActiveWheel(Wheel wheel)
	{
		ActiveWheel = wheel;

		// Update the visibility of chevrons based on the active wheel
		SetVisibility(_minutesChevronUp, ActiveWheel == Wheel.Minute);
		SetVisibility(_minutesChevronDown, ActiveWheel == Wheel.Minute);
		SetVisibility(_secondsChevronUp, ActiveWheel == Wheel.Second);
		SetVisibility(_secondsChevronDown, ActiveWheel == Wheel.Second);
	}

	public void UpdateWheels(int minutes, int seconds)
	{
		// Update minute wheel
		SetText(_minutesCenterLabel, minutes.ToString("D2"));
		SetText(_minutesTopLabel, ((minutes + 1) % 60).ToString("D2"));
		SetText(_minutesBottomLabel, ((minutes - 1 + 60) % 60).ToString("D2"));

		// Update second wheel
		SetText(_secondsCenterLabel, seconds.ToString("D2"));
		SetText(_secondsTopLabel, ((seconds + 5) % 60).ToString("D2"));
		SetText(_secondsBottomLabel, ((seconds - 5 + 60) % 60).ToString("D2"));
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
