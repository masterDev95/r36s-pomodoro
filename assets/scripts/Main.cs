using Godot;

public partial class Main : Control
{
	private TimerHud _timerHud;
	private InputManager _inputManager;
	private TimerManager _timerManager;

	public override void _Ready()
	{
		AudioStreamPlayer endSound = GetNode<AudioStreamPlayer>("EndSound");
		WheelsContainer wheelsController = GetNode<WheelsContainer>("MainLayout/WheelLayout/WheelsContainer");
		_timerHud = new TimerHud(this, wheelsController);

		_timerManager = new TimerManager(wheelsController, endSound);
		_inputManager = new InputManager();
		_inputManager.SetController(_timerManager);
		AddChild(_inputManager);

		_timerHud.Update(_timerManager);
	}

	public override void _Process(double delta)
	{
		_timerManager.UpdateTimer(delta);
		_timerHud.Update(_timerManager);
	}
}
