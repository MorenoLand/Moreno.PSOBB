namespace PsoBB.Rendering;

using PsoBB.Mathematics;

/// <summary>
/// Ninja constant-color pipeline state: the material record the strip builders stamp into expanded
/// vertices, the lighting flags that select between raw material colors and ambient-modulated
/// colors, and the device material floats uploaded for lit strips.
/// </summary>
public static class NinjaMaterialState
{
	private const float ColorScale = 255.0f;

	/// <summary>Gets or sets the strip lighting mode flags at <c>0x00AF034C</c>: bit 0x10 packs ambient light into the strip color, bit 0x20 packs the material color modulated by ambient light, and bit 0x8000 survives pipeline resets.</summary>
	[OriginalGlobal(0x00AF034C)]
	public static uint LightingModeFlags { get; set; }

	/// <summary>Gets the device material floats at <c>0x00ACC120</c>: diffuse red, green, blue, alpha followed by ambient red, green, blue, alpha.</summary>
	[OriginalGlobal(0x00ACC120)]
	public static float[] MaterialFloats { get; } = new float[8];

	/// <summary>Gets or sets the strip vertex color mode at <c>0x00ACC168</c>: eight for ambient-packed strips, sixteen for material-lit strips.</summary>
	[OriginalGlobal(0x00ACC168)]
	public static uint VertexColorMode { get; set; }

	/// <summary>Gets or sets the constant diffuse color the strip builders stamp into vertices at <c>0x00ACC16C</c>.</summary>
	[OriginalGlobal(0x00ACC16C)]
	public static uint ConstantDiffuseColor { get; set; }

	/// <summary>Gets or sets the ambient-lit material color the strip builders stamp into vertices at <c>0x00ACC180</c>.</summary>
	[OriginalGlobal(0x00ACC180)]
	public static uint AmbientMaterialColor { get; set; }

	/// <summary>Gets or sets the cached shade index at <c>0x00ACC184</c>; minus one after a reset until a strip walk reselects it.</summary>
	[OriginalGlobal(0x00ACC184)]
	public static int ActiveShadeIndex { get; set; }

	/// <summary>Gets or sets the strip draw phase marker at <c>0x00ACC188</c>, set while an indexed strip walk runs.</summary>
	[OriginalGlobal(0x00ACC188)]
	public static uint DrawPhase { get; set; }

	/// <summary>
	/// Resets every constant-color global to its shipped value.
	/// </summary>
	public static void ResetGlobals()
	{
		LightingModeFlags = 0;
		Array.Clear(MaterialFloats);
		VertexColorMode = 0;
		ConstantDiffuseColor = 0;
		AmbientMaterialColor = 0;
		ActiveShadeIndex = 0;
		DrawPhase = 0;
	}

	/// <summary>
	/// Uploads a material's diffuse and ambient colors to the device when the material upload flag is
	/// set, then selects the color the strip builders stamp: the material color modulated by the
	/// ambient light, the raw diffuse color, or no update at all.
	/// </summary>
	/// <param name="ambientColor">The material ambient color as packed ARGB.</param>
	/// <param name="diffuseColor">The material diffuse color as packed ARGB.</param>
	/// <param name="submitMaterial">Receives the eight uploaded device material floats.</param>
	/// <returns>The color that was selected for the strip builders.</returns>
	[Original(0x00832C94)]
	public static uint ApplyMaterialColor(uint ambientColor, uint diffuseColor, Action<ReadOnlySpan<float>>? submitMaterial = null)
	{
		if ((NinjaColorState.StreamStateFlags & 8u) != 0)
		{
			MaterialFloats[0] = (float)(((double)((diffuseColor >> 16) & 0xFF) + 0.0) / ColorScale);
			MaterialFloats[1] = (float)(((double)((diffuseColor >> 8) & 0xFF) + 0.0) / ColorScale);
			MaterialFloats[2] = (float)(((double)(diffuseColor & 0xFF) + 0.0) / ColorScale);
			MaterialFloats[3] = (float)(((double)((diffuseColor >> 24) & 0xFF) + 0.0) / ColorScale);
			MaterialFloats[4] = (float)(((double)((ambientColor >> 16) & 0xFF) + 0.0) / ColorScale);
			MaterialFloats[5] = (float)(((double)((ambientColor >> 8) & 0xFF) + 0.0) / ColorScale);
			MaterialFloats[6] = (float)(((double)(ambientColor & 0xFF) + 0.0) / ColorScale);
			MaterialFloats[7] = (float)(((double)((ambientColor >> 24) & 0xFF) + 0.0) / ColorScale);
			submitMaterial?.Invoke(MaterialFloats);
		}

		uint result;
		if ((LightingModeFlags & 0x20u) != 0)
		{
			double red = ModulateChannel((diffuseColor >> 16) & 0xFF, NinjaColorState.AmbientRed);
			red = ClampUnit(red);
			double green = ModulateChannel((diffuseColor >> 8) & 0xFF, NinjaColorState.AmbientGreen);
			green = ClampUnit(green);
			double blue = ModulateChannel(diffuseColor & 0xFF, NinjaColorState.AmbientBlue);
			if (blue < 0.0)
				blue = 0.0;
			double alpha = ModulateChannel((diffuseColor >> 24) & 0xFF, NinjaColorState.AmbientAlpha);
			alpha = ClampUnit(alpha);
			uint blueByte = unchecked((uint)(byte)FloatingPointMath.TruncateToInt64(blue * ColorScale));
			uint greenByte = unchecked((uint)(byte)FloatingPointMath.TruncateToInt64(green * ColorScale));
			uint redByte = unchecked((uint)(byte)FloatingPointMath.TruncateToInt64(red * ColorScale));
			uint alphaByte = unchecked((uint)(byte)FloatingPointMath.TruncateToInt64(alpha * ColorScale));
			AmbientMaterialColor = (alphaByte << 24) | (redByte << 16) | (greenByte << 8) | blueByte;
			result = blueByte;
		}
		else if ((LightingModeFlags & 0x10u) == 0)
		{
			ConstantDiffuseColor = diffuseColor;
			result = diffuseColor;
		}
		else
		{
			result = LightingModeFlags;
		}

		return result;
	}

	/// <summary>
	/// Enables the constant-color strip path: binds the strip texture states, selects the packed
	/// color from the ambient light per the lighting flags, and records the translucent bit when the
	/// ambient alpha falls below the mode's threshold.
	/// </summary>
	/// <param name="submitRenderState">Receives each device render state update as (state, value).</param>
	[Original(0x00831E2C)]
	public static void BeginConstantColorStrips(Action<int, int>? submitRenderState = null)
	{
		submitRenderState?.Invoke(145, 1);
		submitRenderState?.Invoke(147, 1);
		uint flags = NinjaColorState.StreamStateFlags | 4u;
		if ((LightingModeFlags & 0x10u) != 0)
		{
			ConstantDiffuseColor = PackAmbientColor();
			if (NinjaColorState.AmbientAlpha < 1.0)
				flags = NinjaColorState.StreamStateFlags | 5u;
			NinjaColorState.StreamStateFlags = flags;
			VertexColorMode = 8;
		}
		else if ((LightingModeFlags & 0x20u) != 0)
		{
			VertexColorMode = 16;
			ConstantDiffuseColor = PackAmbientColor();
			if (NinjaColorState.AmbientAlpha < 0.0)
				flags = NinjaColorState.StreamStateFlags | 5u;
			NinjaColorState.StreamStateFlags = flags;
		}
		else
		{
			NinjaColorState.StreamStateFlags |= 4u;
		}
	}

	/// <summary>
	/// Clears the constant-color pipeline state and restores the reset-surviving lighting flag.
	/// </summary>
	/// <returns>The resulting strip state flags.</returns>
	[Original(0x00831DF4)]
	public static uint ResetConstantColorState()
	{
		ActiveShadeIndex = -1;
		NinjaColorState.StreamStateFlags = 0;
		DrawPhase = 0;
		VertexColorMode = 0;
		if ((LightingModeFlags & 0x8000u) != 0)
			NinjaColorState.StreamStateFlags |= 0x21u;
		return NinjaColorState.StreamStateFlags;
	}

	private static uint PackAmbientColor() =>
		unchecked((uint)(byte)FloatingPointMath.TruncateToInt64((double)NinjaColorState.AmbientBlue * ColorScale))
		| (unchecked((uint)(byte)FloatingPointMath.TruncateToInt64((double)NinjaColorState.AmbientGreen * ColorScale)) << 8)
		| (unchecked((uint)(byte)FloatingPointMath.TruncateToInt64((double)NinjaColorState.AmbientRed * ColorScale)) << 16)
		| (unchecked((uint)(byte)FloatingPointMath.TruncateToInt64((double)NinjaColorState.AmbientAlpha * ColorScale)) << 24);

	private static double ModulateChannel(uint channel, float ambient) => ((double)channel + 0.0) / ColorScale + ambient;

	private static double ClampUnit(double value)
	{
		if (value < 0.0)
			return 0.0;
		return value > 1.0 ? 1.0 : value;
	}
}
