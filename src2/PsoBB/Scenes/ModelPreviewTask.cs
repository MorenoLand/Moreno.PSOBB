using PsoBB.Core;
using PsoBB.Mathematics;

namespace PsoBB.Scenes;

/// <summary>The native services the model preview task at 0x00408CB4..0x00408F21 calls.</summary>
public interface IModelPreviewHost : INativeObjectHost
{
	/// <summary>0x6C1BCC: returns the player record pointer; the argument is ignored (cdecl).</summary>
	uint GetPlayerRecord(int which);

	/// <summary>0x6ABEFC: creates the preview model of a player record and returns it (cdecl).</summary>
	uint CreatePreviewModel(uint record);

	/// <summary>0x6AC1A4: copies the three floats at <paramref name="vector"/> to the model's position +0x38 (thiscall, ret 4).</summary>
	void SetPosition(uint model, uint vector);

	/// <summary>0x6AC1A4 given a vector the caller built on its stack.</summary>
	void SetPosition(uint model, ReadOnlySpan<float> vector);

	/// <summary>0x6AC1BC: applies the preview motion of an entry to the model (thiscall, ret 4).</summary>
	void ApplyPreviewMotion(uint model, int index);

	/// <summary>0x5D6A3C: resets a 20-byte item record (thiscall).</summary>
	void ResetItem(Span<byte> item);

	/// <summary>0x4D31F4: switches the field camera to a mode (cdecl).</summary>
	void SwitchCameraMode(int index);

	/// <summary>0x4D3374: copies a camera request's eye, target and field of view to the active mode (cdecl pointer).</summary>
	void ApplyCameraRequest(ReadOnlySpan<uint> request);

	/// <summary>0x794418: sets a light's direction (pointer) and colour (four floats) (cdecl index, direction, colour).</summary>
	void SetLight(int index, uint direction, ReadOnlySpan<float> color);
}

/// <summary>
/// The model preview task (vtable <c>0xAF25B0</c>): a player preview model held at <c>0xA3AD34</c>, placed, posed and
/// lit for the entry selected at <c>0xA3AD30</c> and the model variant from its flags.
/// </summary>
public static class ModelPreviewTask
{
	/// <summary>The task's vtable.</summary>
	public const uint Vtable = 0x00AF25B0;

	/// <summary>The selected entry (a signed byte).</summary>
	public const uint Selection = 0x00A3AD30;

	/// <summary>The global holding the preview model.</summary>
	public const uint PreviewModel = 0x00A3AD34;

	/// <summary>The global the selection stores the model variant in.</summary>
	public const uint Variant = 0x00A3AD38;

	/// <summary>The difficulty global; the selection is ignored on Ultimate (3).</summary>
	public const uint Difficulty = 0x00A9CD68;

	/// <summary>The global that blocks the selection while non-zero.</summary>
	public const uint SelectionBlock = 0x00A9C1F4;

	/// <summary>The light directions, 12 bytes per entry.</summary>
	public const uint LightDirections = 0x008F93A0;

	/// <summary>The light colours, four bytes per entry.</summary>
	public const uint LightColors = 0x008F9440;

	/// <summary>The colour divisor at <c>0x8F94A8</c> (255).</summary>
	public static readonly float ColorDivisor = BitConverter.UInt32BitsToSingle(0x437F0000);

	/// <summary>The yaw scale numerator at <c>0x8F94A4</c> (65536).</summary>
	public static readonly float TurnUnits = BitConverter.UInt32BitsToSingle(0x47800000);

	/// <summary>The yaw scale denominator at <c>0x8F94A0</c> (360).</summary>
	public static readonly float FullCircle = BitConverter.UInt32BitsToSingle(0x43B40000);

	/// <summary>The position and yaw tables per variant (12 bytes per entry; the yaw is the first dword of its entry).</summary>
	private static readonly (uint Positions, uint Yaws)[] Placements = [(0x008F9080, 0x008F8FE4), (0x008F91C0, 0x008F9124), (0x008F9300, 0x008F9264)];

	/// <summary>The destructor.</summary>
	[Original(0x00408CD8)]
	public static void Destroy(uint instance, INativeMemory memory, IModelPreviewHost host) => NativeObjects.Destroy(instance, Vtable, memory, host);

	/// <summary>The deleting destructor (thiscall flags, ret 4).</summary>
	[Original(0x00408CB4)]
	public static void Delete(uint instance, int flags, INativeMemory memory, IModelPreviewHost host) =>
		NativeObjects.Delete(instance, flags, i => Destroy(i, memory, host), host);

	/// <summary>
	/// The constructor (thiscall parent, ret 4): clears the selection, creates the preview model from the player record,
	/// holds it at <c>0xA3AD34</c> and moves it to (-2000, 0, 0).
	/// </summary>
	[Original(0x00408D28)]
	public static uint Construct(uint instance, uint parent, INativeMemory memory, IModelPreviewHost host)
	{
		host.ConstructBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteByte(Selection, 0);
		ReadOnlySpan<float> position = [-2000f, 0f, 0f];
		uint model = host.CreatePreviewModel(host.GetPlayerRecord(0xFFFF));
		memory.WriteUInt32(PreviewModel, model);
		host.SetPosition(model, position);
		Span<byte> item = stackalloc byte[0x14];
		host.ResetItem(item);
		return instance;
	}

	/// <summary>The step: places the camera and sets the light of the selection.</summary>
	[Original(0x00408DC4)]
	public static void Step(INativeMemory memory, IModelPreviewHost host)
	{
		PlaceCamera(host);
		SetSelectionLight(memory, host);
	}

	/// <summary>Switches the camera to mode 9 and applies the fixed request (word +0x14 0x1693, field of view -1).</summary>
	[Original(0x00408DD8)]
	public static void PlaceCamera(IModelPreviewHost host)
	{
		host.SwitchCameraMode(9);
		Span<uint> request = stackalloc uint[13];
		request[5] = 0x1693;
		request[9] = 0x428F2F9E;
		request[12] = 0xBF800000;
		host.ApplyCameraRequest(request);
	}

	/// <summary>Sets light 0 to the selection's direction and its colour bytes over 255.</summary>
	[Original(0x00408E28)]
	public static void SetSelectionLight(INativeMemory memory, IModelPreviewHost host)
	{
		int index = (sbyte)memory.ReadByte(Selection);
		uint colors = LightColors + 4 * (uint)index;
		ReadOnlySpan<float> color =
		[
			(float)(memory.ReadByte(colors) / (double)ColorDivisor),
			(float)(memory.ReadByte(colors + 1) / (double)ColorDivisor),
			(float)(memory.ReadByte(colors + 2) / (double)ColorDivisor),
			(float)(memory.ReadByte(colors + 3) / (double)ColorDivisor),
		];
		host.SetLight(0, LightDirections + 12 * (uint)index, color);
	}

	/// <summary>Selects an entry (cdecl char): stores it and the model variant, then places the model; ignored on Ultimate or while blocked.</summary>
	[Original(0x00408EB0)]
	public static void Select(sbyte selection, INativeMemory memory, IModelPreviewHost host)
	{
		if (memory.ReadUInt32(Difficulty) == 3 || memory.ReadUInt32(SelectionBlock) != 0)
			return;
		memory.WriteByte(Selection, (byte)selection);
		int variant = ModelVariant(memory.ReadUInt32(PreviewModel), memory);
		memory.WriteUInt32(Variant, (uint)variant);
		PlaceModel(variant, selection, memory, host);
	}

	/// <summary>Returns the model's variant (model in eax): 2 when +0x964 has bit 7, else 1 with bit 6, else 0.</summary>
	[Original(0x00408EF8)]
	public static int ModelVariant(uint model, INativeMemory memory)
	{
		uint flags = memory.ReadUInt32(model + 0x964);
		if ((flags & 0x80) != 0)
			return 2;
		return (flags & 0x40) != 0 ? 1 : 0;
	}

	/// <summary>
	/// Places the preview model for the variant (eax) and the entry (dl): the entry's position, its yaw in degrees as turn
	/// units at +0x60 and its preview motion; variants other than 0..2 do nothing.
	/// </summary>
	[Original(0x00408F21)]
	public static void PlaceModel(int variant, sbyte selection, INativeMemory memory, IModelPreviewHost host)
	{
		if ((uint)variant >= (uint)Placements.Length)
			return;
		(uint positions, uint yaws) = Placements[variant];
		uint entry = 12 * (uint)selection;
		host.SetPosition(memory.ReadUInt32(PreviewModel), positions + entry);
		double turn = (int)memory.ReadUInt32(yaws + entry) * (double)TurnUnits / FullCircle;
		uint model = memory.ReadUInt32(PreviewModel);
		memory.WriteUInt32(model + 0x60, (uint)FloatingPointMath.TruncateToInt32(turn));
		host.ApplyPreviewMotion(model, selection);
	}
}
