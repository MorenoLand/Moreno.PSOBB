using PsoBB.Mathematics;

namespace PsoBB.Gui;

/// <summary>
/// Represents one rotating quad panel driven by <see cref="DualPanelFlipWidget"/>.
/// </summary>
public sealed class DualFlipPanelState
{
	/// <summary>Gets or sets the screen X coordinate (<c>+0x08</c>).</summary>
	public float X { get; set; }

	/// <summary>Gets or sets the screen Y coordinate (<c>+0x0C</c>).</summary>
	public float Y { get; set; }

	/// <summary>Gets or sets the sort depth value (<c>+0x18</c>, <c>0.6f</c> in front or <c>0.1f</c> in back).</summary>
	public float Depth { get; set; }

	/// <summary>Gets or sets the packed ARGB panel tint color (<c>+0x2C</c>).</summary>
	public uint Color { get; set; }
}

/// <summary>
/// Steps a two-panel card-flip animation and computes positions, depth layers, and backface dimming colors (<c>0x0074946C</c>).
/// </summary>
public sealed class DualPanelFlipWidget
{
	private const int AngleFrontA = 0xB300;
	private const int AngleFrontB = 0x13300;
	private const int AngleStep = 0xC00;
	private const float FrontDepth = 0.6f;
	private const float BackDepth = 0.1f;
	private const float RadiusX = 75.0f;
	private const float CenterX = 28.0f;
	private const float RadiusY = 35.0f;
	private const float CenterY = 45.0f;

	/// <summary>Gets the primary panel updated at slot <c>0</c> (<c>*(*(this + 0x28))</c>).</summary>
	public DualFlipPanelState PrimaryPanel { get; } = new();

	/// <summary>Gets the secondary panel updated at slot <c>8</c> (<c>*(*(this + 0x28) + 0x20)</c>).</summary>
	public DualFlipPanelState SecondaryPanel { get; } = new();

	/// <summary>Gets or sets the target side (<c>+0x62</c>: <c>&lt;= 0</c> targets <c>0xB300</c>, <c>&gt; 0</c> targets <c>0x13300</c>).</summary>
	public sbyte TargetSide { get; set; }

	/// <summary>Gets or sets whether <see cref="PrimaryPanel"/> faces front (<c>+0x64</c>).</summary>
	public byte PrimaryFrontFlag { get; set; }

	/// <summary>Gets or sets whether <see cref="SecondaryPanel"/> faces front (<c>+0x65</c>).</summary>
	public byte SecondaryFrontFlag { get; set; }

	/// <summary>Gets or sets the current 16-bit turn angle accumulator (<c>+0x68</c>).</summary>
	public int Angle { get; set; }

	/// <summary>
	/// Advances <see cref="Angle"/> toward the target side and updates both panels' positions, depth, and backface shading.
	/// </summary>
	[Original(0x0074946C)]
	public void StepAnimation()
	{
		int target = TargetSide <= 0 ? AngleFrontA : AngleFrontB;
		int angle = Angle;
		if (angle != target)
		{
			angle = unchecked((ushort)(target - angle)) >= AngleStep ? angle + AngleStep : target;
			Angle = angle;
		}

		bool flipped = (angle & 0x8000) != 0;
		PrimaryFrontFlag = flipped ? (byte)0 : (byte)1;
		SecondaryFrontFlag = flipped ? (byte)1 : (byte)0;

		if (flipped)
		{
			UpdatePanel(SecondaryPanel, angle, angle - AngleFrontA);
			UpdatePanel(PrimaryPanel, angle + 0x8000, angle - 0x3300);
		}
		else
		{
			UpdatePanel(SecondaryPanel, angle + 0x8000, angle - 0x3300);
			UpdatePanel(PrimaryPanel, angle, angle - AngleFrontA);
		}
	}

	private static void UpdatePanel(DualFlipPanelState panel, int panelAngle, int shadeAngle)
	{
		float sine = (float)FixedPointTrigonometry.Sine(panelAngle);
		double cosine = FixedPointTrigonometry.Cosine(panelAngle);
		panel.X = (float)(cosine * RadiusX + CenterX);
		panel.Y = (float)(sine * RadiusY + CenterY);

		if (((panelAngle - 0x7300) & 0x8000) != 0)
		{
			double brightness = (FixedPointTrigonometry.Cosine(shadeAngle) * 0.5f + 1.0f) * 255.0f;
			byte channel = unchecked((byte)FloatingPointMath.TruncateToInt64(brightness));
			panel.Depth = BackDepth;
			panel.Color = 0xFF000000u | ((uint)channel << 16) | ((uint)channel << 8) | channel;
		}
		else
		{
			panel.Depth = FrontDepth;
			panel.Color = 0xFFFFFFFFu;
		}
	}
}
