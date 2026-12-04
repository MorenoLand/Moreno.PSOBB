using PsoBB.Save;

namespace PsoBB.Input;

/// <summary>
/// Represents analog stick axes paired with one <see cref="ControllerButtonState"/> port for menu polling (<c>0x00AAE75C</c>).
/// </summary>
public sealed class MenuControllerPort
{
	/// <summary>Gets or sets the digital controller state (<c>+0x00</c>).</summary>
	public ControllerButtonState Digital { get; set; } = new();

	/// <summary>Gets or sets the signed 16-bit analog stick X axis (<c>+0x14</c>).</summary>
	public short AnalogX { get; set; }

	/// <summary>Gets or sets the signed 16-bit analog stick Y axis (<c>+0x16</c>).</summary>
	public short AnalogY { get; set; }
}

/// <summary>
/// Polls controller buttons and analog sticks into edge-triggered and auto-repeating menu navigation masks (<c>0x004F3B9C</c>).
/// </summary>
public static class MenuNavigationInput
{
	/// <summary>Dead-zone threshold applied to analog axes when no digital direction is held.</summary>
	public const short AnalogThreshold = 115;

	/// <summary>Digital/analog Up mask (<c>0x00A0F664</c>).</summary>
	public const uint UpMask = 0x10000u;

	/// <summary>Digital/analog Down mask (<c>0x00A0F668</c>).</summary>
	public const uint DownMask = 0x20000u;

	/// <summary>Digital/analog Left mask (<c>0x00A0F66C</c>).</summary>
	public const uint LeftMask = 0x40000u;

	/// <summary>Digital/analog Right mask (<c>0x00A0F670</c>).</summary>
	public const uint RightMask = 0x80000u;

	/// <summary>Confirm action mask (<c>0x00A0F674</c>).</summary>
	public const uint ConfirmMask = 0x1u;

	/// <summary>Cancel action mask (<c>0x00A0F678</c>).</summary>
	public const uint CancelMask = 0x4u;

	private static readonly uint[] DirectionMasks = [UpMask, DownMask, LeftMask, RightMask];
	private const uint AllDirectionsMask = UpMask | DownMask | LeftMask | RightMask;

	/// <summary>Gets the active controller ports indexed by active player port (<c>0x00AAE75C</c>).</summary>
	[OriginalGlobal(0x00AAE75C)]
	public static MenuControllerPort[] Ports { get; } = [new(), new(), new(), new()];

	/// <summary>Gets or sets the active directional auto-repeat mask (<c>0x00A7260C</c>).</summary>
	[OriginalGlobal(0x00A7260C)]
	public static uint RepeatDirection { get; set; }

	/// <summary>Gets or sets the directional auto-repeat frame counter (<c>0x00A72610</c>).</summary>
	[OriginalGlobal(0x00A72610)]
	public static int RepeatTimer { get; set; }

	/// <summary>Gets or sets the current combined held navigation and action buttons (<c>0x00A72614</c>).</summary>
	[OriginalGlobal(0x00A72614)]
	public static uint HeldButtons { get; set; }

	/// <summary>Gets or sets buttons newly pressed this frame (<c>0x00A72618</c>).</summary>
	[OriginalGlobal(0x00A72618)]
	public static uint PressedButtons { get; set; }

	/// <summary>Gets or sets directional repeat pulses emitted this frame (<c>0x00A7261C</c>).</summary>
	[OriginalGlobal(0x00A7261C)]
	public static uint RepeatButtons { get; set; }

	/// <summary>
	/// Resets all menu navigation input globals to zero.
	/// </summary>
	public static void ResetGlobals()
	{
		for (int i = 0; i < Ports.Length; i++)
		{
			Ports[i].AnalogX = 0;
			Ports[i].AnalogY = 0;
			Ports[i].Digital.Buttons = 0;
			Array.Clear(Ports[i].Digital.HeldFrameCounters);
		}

		RepeatDirection = 0;
		RepeatTimer = 0;
		HeldButtons = 0;
		PressedButtons = 0;
		RepeatButtons = 0;
	}

	/// <summary>
	/// Samples the active controller port's digital and analog inputs, updating <see cref="HeldButtons"/>,
	/// <see cref="PressedButtons"/>, and directional <see cref="RepeatButtons"/> (<c>0x004F3B9C</c>).
	/// </summary>
	/// <returns>The updated repeat counter result (<c>0</c> when cleared or freshly pressed).</returns>
	[Original(0x004F3B9C)]
	public static int Poll()
	{
		uint prevHeld = HeldButtons;
		MenuControllerPort port = Ports[SystemSave.BuildMode()];
		uint held = port.Digital.Buttons;
		HeldButtons = held;

		if ((held & AllDirectionsMask) == 0)
		{
			if (port.AnalogX < -AnalogThreshold)
			{
				held |= LeftMask;
			}
			else if (port.AnalogX > AnalogThreshold)
			{
				held |= RightMask;
			}
			else if (port.AnalogY < -AnalogThreshold)
			{
				held |= DownMask;
			}
			else if (port.AnalogY > AnalogThreshold)
			{
				held |= UpMask;
			}
			else
			{
				for (int i = 0; i < DirectionMasks.Length; i++)
				{
					if (port.Digital.IsPressed(DirectionMasks[i]))
					{
						held |= DirectionMasks[i];
						break;
					}
				}
			}

			HeldButtons = held;
		}

		if ((held & ConfirmMask) == 0 && port.Digital.IsPressed(ConfirmMask))
		{
			held |= ConfirmMask;
			HeldButtons = held;
		}

		if ((held & CancelMask) == 0 && port.Digital.IsPressed(CancelMask))
		{
			held |= CancelMask;
			HeldButtons = held;
		}

		PressedButtons = held & ~prevHeld;

		uint activeDirs = held & AllDirectionsMask;
		if (activeDirs == 0)
		{
			RepeatTimer = 0;
			RepeatDirection = 0;
			RepeatButtons = 0;
			return 0;
		}

		if ((activeDirs & RepeatDirection) != 0)
		{
			int nextTimer = RepeatTimer + 1;
			if (RepeatTimer == 6 || nextTimer >= 10)
			{
				RepeatTimer = 7;
				RepeatButtons = RepeatDirection;
			}
			else
			{
				RepeatButtons = 0;
				RepeatTimer = nextTimer;
			}
			return nextTimer;
		}

		int idx = 0;
		uint pick = DirectionMasks[0];
		for (uint rem = activeDirs & ~pick; rem != 0; rem &= ~pick)
			pick = DirectionMasks[++idx];

		RepeatTimer = 0;
		RepeatDirection = pick & activeDirs;
		RepeatButtons = RepeatDirection;
		return 0;
	}
}
