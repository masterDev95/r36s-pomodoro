using Godot;
using static WheelsContainer;

/// <summary>
/// Parses raw input events, applies per-action cooldowns and turns pressed actions into high-level
/// intents that a timer controller can react to. Keeping this bookkeeping out of the coordinator lets
/// Main stay focused on timer state and display instead of input handling.
/// </summary>
public partial class InputManager : Node
{
	// Direction of a duration adjustment understood by the controller. Increase/Decrease always move by
	// one 5-second step regardless of the active wheel, while Up/Down are wheel-aware (see Main).
	public enum AdjustAction
	{
		Increase,
		Decrease,
		Up,
		Down
	}

	// Contract between this manager and the timer controller. Main implements it to react to intents; a
	// false return signals that an event was not consumed (for example while running), so callers skip it.
	internal interface IController
	{
		/// <summary>Starts or pauses the timer. Returns true when the event should be consumed.</summary>
		bool Toggle();

		/// <summary>Restores the full duration from scratch. Returns true when the event should be consumed.</summary>
		bool Reset();

		/// <summary>Sets the active wheel (minute or second) used for wheel-aware adjustments.</summary>
		void SelectWheel(Wheel wheel);

		/// <summary>Applies a wheel-aware duration change. Returns true when applied, false otherwise.</summary>
		bool AdjustDuration(AdjustAction action);
	}

	private const double TimerActionButtonCooldownMs = 150.0;
	private const double TurboTimerButtonCooldownMs = 50.0;

	private IController _controller;
	private double _timerActionButtonCooldownMs = 0;
	private double _turboTimerButtonCooldownMs = 0;

	/// <summary>Wires the timer controller that reacts to the intents produced here. Internal: only Main uses it.</summary>
	internal void SetController(IController controller) => _controller = controller;

	public override void _Process(double delta)
	{
		UpdateCooldowns(delta);
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (@event.IsEcho())
			return;

		HandleTimerActions(@event);
		HandleWheelSelection(@event);
		HandleAdjustments(@event);
	}

	private void HandleTimerActions(InputEvent @event)
	{
		if (@event.IsActionPressed("timer_toggle") && _controller.Toggle())
			GetViewport().SetInputAsHandled();

		if (@event.IsActionPressed("timer_reset") && _controller.Reset())
			GetViewport().SetInputAsHandled();
	}

	private void HandleWheelSelection(InputEvent @event)
	{
		if (@event.IsActionPressed("ui_left"))
		{
			_controller.SelectWheel(Wheel.Minute);
			GetViewport().SetInputAsHandled();
		}

		if (@event.IsActionPressed("ui_right"))
		{
			_controller.SelectWheel(Wheel.Second);
			GetViewport().SetInputAsHandled();
		}
	}

	private void HandleAdjustments(InputEvent @event)
	{
		// Turbo adjustments use their own faster 50 ms cooldown.
		if (@event.IsActionPressed("turbo_increase"))
		{
			if (_turboTimerButtonCooldownMs <= 0.0 && _controller.AdjustDuration(AdjustAction.Increase))
			{
				GetViewport().SetInputAsHandled();
				_turboTimerButtonCooldownMs = TurboTimerButtonCooldownMs;
			}

			return;
		}

		if (@event.IsActionPressed("turbo_decrease"))
		{
			if (_turboTimerButtonCooldownMs <= 0.0 && _controller.AdjustDuration(AdjustAction.Decrease))
			{
				GetViewport().SetInputAsHandled();
				_turboTimerButtonCooldownMs = TurboTimerButtonCooldownMs;
			}

			return;
		}

		// Standard adjustments share the slower 150 ms cooldown and are only applied when stopped.
		if (@event.IsActionPressed("timer_increase"))
		{
			if (_timerActionButtonCooldownMs <= 0.0 && _controller.AdjustDuration(AdjustAction.Increase))
			{
				GetViewport().SetInputAsHandled();
				_timerActionButtonCooldownMs = TimerActionButtonCooldownMs;
			}

			return;
		}

		if (@event.IsActionPressed("timer_decrease"))
		{
			if (_timerActionButtonCooldownMs <= 0.0 && _controller.AdjustDuration(AdjustAction.Decrease))
			{
				GetViewport().SetInputAsHandled();
				_timerActionButtonCooldownMs = TimerActionButtonCooldownMs;
			}

			return;
		}

		if (@event.IsActionPressed("ui_up"))
		{
			if (_timerActionButtonCooldownMs <= 0.0 && _controller.AdjustDuration(AdjustAction.Up))
			{
				GetViewport().SetInputAsHandled();
				_timerActionButtonCooldownMs = TimerActionButtonCooldownMs;
			}

			return;
		}

		if (@event.IsActionPressed("ui_down"))
		{
			if (_timerActionButtonCooldownMs <= 0.0 && _controller.AdjustDuration(AdjustAction.Down))
			{
				GetViewport().SetInputAsHandled();
				_timerActionButtonCooldownMs = TimerActionButtonCooldownMs;
			}
		}
	}

	private void UpdateCooldowns(double delta)
	{
		_timerActionButtonCooldownMs = Mathf.Max(0.0, _timerActionButtonCooldownMs - delta * 1000.0);
		_turboTimerButtonCooldownMs = Mathf.Max(0.0, _turboTimerButtonCooldownMs - delta * 1000.0);
	}
}
