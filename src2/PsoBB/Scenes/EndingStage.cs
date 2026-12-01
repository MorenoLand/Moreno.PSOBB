using PsoBB.Core;

namespace PsoBB.Scenes;

/// <summary>The native services the ending stage, camera and effect ring at 0x0040A0C4..0x0040AA28 call.</summary>
public interface IEndingStageHost : INativeObjectHost
{
	/// <summary>0x4D45C0: resets the camera up axis at <c>0xA489CC</c> to (0, 1, 0) (cdecl).</summary>
	void ResetCameraUpAxis();

	/// <summary>0x81E1F4: switches the camera to mode 9 at the origin, looking along (0, 0, -100) (cdecl).</summary>
	void ResetCamera();

	/// <summary>0x4D31F4: switches the camera to a mode (cdecl); the result is ignored.</summary>
	void SelectCameraMode(int mode);

	/// <summary>0x82DCBC: the sine of an angle in 16-bit turn units (angle in ecx, result in st(0)).</summary>
	float Sine(int angle);

	/// <summary>0x82DDD8: the cosine of an angle in 16-bit turn units (angle in ecx, result in st(0)).</summary>
	float Cosine(int angle);

	/// <summary>0x82DEF4: the squared length of the vector of three floats at ecx (result in st(0)).</summary>
	float SquaredLength(uint vector);

	/// <summary>0x82DF08: normalizes the local vector at ecx in place and returns its length in st(0).</summary>
	float Normalize(Span<float> vector);

	/// <summary>0x4D45A0: copies the vector of three floats it is given into the camera up axis (cdecl).</summary>
	void SetCameraUpAxis(uint vector);

	/// <summary>0x4D33C0: places the active camera mode's eye and target from two vectors of three floats (cdecl).</summary>
	void PlaceCamera(uint position, uint direction);

	/// <summary>0x86B688: fills <paramref name="size"/> bytes with <paramref name="value"/> (cdecl memset).</summary>
	void FillMemory(uint destination, int value, int size);

	/// <summary>0x50A664: creates an effect record from a position, a second vector, a sprite, an owned flag and flags (cdecl).</summary>
	uint CreateEffect(uint position, uint secondary, int sprite, int selfOwned, int flags);
}

/// <summary>The start of the ending fade object's level ramp (thiscall on the fade object, one argument).</summary>
public static class EndingFadeLevel
{
	/// <summary>
	/// Mode 1 sets the level (+0x2C) to 0 rising by 0.025 per step (+0x34), mode 2 sets it to 1 falling by 1/15;
	/// both clear +0x30, other modes change nothing.
	/// </summary>
	[Original(0x0040A080)]
	public static void Start(uint instance, int mode, INativeMemory memory)
	{
		if (mode == 1)
		{
			memory.WriteUInt32(instance + 0x2C, 0);
			memory.WriteUInt32(instance + 0x30, 0);
			memory.WriteUInt32(instance + 0x34, 0x3CCCCCCD);
		}
		else if (mode == 2)
		{
			memory.WriteUInt32(instance + 0x2C, 0x3F800000);
			memory.WriteUInt32(instance + 0x30, 0);
			memory.WriteUInt32(instance + 0x34, 0xBD888889);
		}
	}
}

/// <summary>
/// The ending camera (vtable <c>0xAF2680</c>, 0x4C bytes): turns by the analog input each step, orbits the stage and eases
/// the camera up axis toward the orbit point.
/// </summary>
public static class EndingCamera
{
	/// <summary>The camera's vtable.</summary>
	public const uint Vtable = 0x00AF2680;

	/// <summary>The global whose dword the camera copies to +4 on construction.</summary>
	public const uint Tag = 0x009A3084;

	/// <summary>The signed analog word that shifts the orbit point sideways.</summary>
	public const uint LateralInput = 0x00AAE8B0;

	/// <summary>The signed analog word that turns the orbit.</summary>
	public const uint TurnInput = 0x00AAE8B6;

	/// <summary>The camera mode the step selects.</summary>
	public const int CameraMode = 9;

	/// <summary>The angle offset (in 16-bit turn units) added to every turn and to the direction's angle.</summary>
	public const int QuarterOffset = 0x1B4;

	/// <summary>The flag at +0x1C: zero mirrors the orbit point.</summary>
	public const uint Side = 0x1C;

	/// <summary>The step counter at +0x20.</summary>
	public const uint Counter = 0x20;

	/// <summary>The orbit angle at +0x24.</summary>
	public const uint Angle = 0x24;

	/// <summary>The camera position (three floats at +0x28).</summary>
	public const uint Position = 0x28;

	/// <summary>The camera direction (three floats at +0x34).</summary>
	public const uint Direction = 0x34;

	/// <summary>The eased up axis (three floats at +0x40).</summary>
	public const uint UpAxis = 0x40;

	private static readonly float Radius = BitConverter.UInt32BitsToSingle(0x42C80000);
	private static readonly float Lift = BitConverter.UInt32BitsToSingle(0x3F99999A);
	private static readonly float Easing = BitConverter.UInt32BitsToSingle(0x41700000);
	private static readonly float Spread = BitConverter.UInt32BitsToSingle(0x3ECCCCCD);
	private static readonly float Reach = BitConverter.UInt32BitsToSingle(0x42C6999A);
	private static readonly float Zero = BitConverter.UInt32BitsToSingle(0x00000000);
	private static readonly float FullCircle = BitConverter.UInt32BitsToSingle(0x43B40000);
	private static readonly float TurnUnits = BitConverter.UInt32BitsToSingle(0x47800000);
	private static readonly float TurnScale = BitConverter.UInt32BitsToSingle(0xBDCCCCCD);

	/// <summary>The camera's deleting destructor.</summary>
	[Original(0x0040A0C4)]
	public static void Delete(uint instance, int flags, INativeMemory memory, IEndingStageHost host) =>
		NativeObjects.Delete(instance, flags, self => Destroy(self, memory, host), host);

	/// <summary>The camera's destructor: stores the vtable, resets the camera up axis, then runs the base destructor.</summary>
	[Original(0x0040A0E8)]
	public static void Destroy(uint instance, INativeMemory memory, IEndingStageHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.ResetCameraUpAxis();
		host.DestroyBase(instance);
	}

	/// <summary>The camera's constructor (thiscall, ret 8): zeroes the counter, angle and up axis, keeps the side flag, resets the camera.</summary>
	[Original(0x0040A144)]
	public static uint Construct(uint instance, uint parent, uint side, INativeMemory memory, IEndingStageHost host)
	{
		host.ConstructBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 0x40, 0);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(Tag));
		memory.WriteUInt32(instance + 0x44, 0);
		memory.WriteUInt32(instance + Counter, 0);
		memory.WriteUInt32(instance + Angle, 0);
		memory.WriteUInt32(instance + Side, side);
		memory.WriteUInt32(instance + 0x48, 0);
		host.ResetCamera();
		return instance;
	}

	/// <summary>
	/// The camera step: turns the orbit angle by the analog input, sets the position and direction on the orbit, eases the
	/// up axis a fifteenth of the way toward the orbit point and hands all three to the camera.
	/// </summary>
	[Original(0x0040A1D4)]
	public static void Step(uint instance, INativeMemory memory, IEndingStageHost host)
	{
		host.SelectCameraMode(CameraMode);
		memory.WriteUInt32(instance + Counter, memory.ReadUInt32(instance + Counter) + 1);
		int lateral = (short)memory.ReadUInt16(LateralInput);
		int turn = (short)memory.ReadUInt16(TurnInput);
		int degrees = (int)(turn * (double)TurnScale);
		int units = (int)(degrees * (double)TurnUnits / FullCircle);
		int angle = unchecked(units / 10 + (int)memory.ReadUInt32(instance + Angle) + QuarterOffset);
		if (angle >= 0x10000)
			angle -= 0x10000;
		memory.WriteUInt32(instance + Angle, (uint)angle);
		WriteSingle(memory, instance + Position, (float)(host.Sine(angle) * (double)Lift));
		WriteSingle(memory, instance + Position + 4, (float)(host.Cosine((int)memory.ReadUInt32(instance + Angle)) * (double)Radius));
		WriteSingle(memory, instance + Position + 8, (float)(host.Sine((int)memory.ReadUInt32(instance + Angle)) * (double)Radius));
		memory.WriteUInt32(instance + Direction, 0);
		int directionAngle = unchecked((int)memory.ReadUInt32(instance + Angle) + QuarterOffset);
		WriteSingle(memory, instance + Direction + 4, (float)(host.Cosine(directionAngle) * (double)Reach));
		directionAngle = unchecked((int)memory.ReadUInt32(instance + Angle) + QuarterOffset);
		WriteSingle(memory, instance + Direction + 8, (float)(host.Sine(directionAngle) * (double)Reach));

		double lift = ReadSingle(memory, instance + Position);
		double depth = ReadSingle(memory, instance + Position + 4);
		double height = ReadSingle(memory, instance + Position + 8);
		double spread = lateral * (double)Spread;
		double x, y, z;
		if (memory.ReadUInt32(instance + Side) == 0)
		{
			x = spread - lift;
			y = -depth;
			z = -height;
		}
		else
		{
			x = spread + Zero + lift;
			y = depth + Zero;
			z = height + Zero;
		}

		Span<float> local = stackalloc float[3];
		float upX = (float)(ReadSingle(memory, instance + UpAxis) + (x - ReadSingle(memory, instance + UpAxis)) / Easing);
		local[0] = upX;
		WriteSingle(memory, instance + UpAxis, upX);
		double currentY = ReadSingle(memory, instance + UpAxis + 4);
		double currentZ = ReadSingle(memory, instance + UpAxis + 8);
		float upY = (float)(currentY + (y - currentY) / Easing);
		WriteSingle(memory, instance + UpAxis + 4, upY);
		local[1] = upY;
		float upZ = (float)(currentZ + (z - currentZ) / Easing);
		WriteSingle(memory, instance + UpAxis + 8, upZ);
		local[2] = upZ;

		float squared = host.SquaredLength(instance + UpAxis);
		if (squared == Zero || float.IsNaN(squared))
			local[1] = 1f;
		else
			host.Normalize(local);
		host.SetCameraUpAxis(instance + UpAxis);
		host.PlaceCamera(instance + Position, instance + Direction);
	}

	private static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	private static void WriteSingle(INativeMemory memory, uint address, float value) =>
		memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));
}

/// <summary>The ending stage (vtable <c>0xAF26F0</c>): creates the ending camera and the effect ring under itself.</summary>
public static class EndingStage
{
	/// <summary>The stage's vtable.</summary>
	public const uint Vtable = 0x00AF26F0;

	/// <summary>The global whose dword the stage copies to +4 on construction.</summary>
	public const uint Tag = 0x009A3088;

	/// <summary>The stage's deleting destructor.</summary>
	[Original(0x0040A3BC)]
	public static void Delete(uint instance, int flags, INativeMemory memory, INativeObjectHost host) =>
		NativeObjects.Delete(instance, flags, self => Destroy(self, memory, host), host);

	/// <summary>The stage's destructor: stores the vtable and runs the base destructor.</summary>
	[Original(0x0040A3E0)]
	public static void Destroy(uint instance, INativeMemory memory, INativeObjectHost host) =>
		NativeObjects.Destroy(instance, Vtable, memory, host);

	/// <summary>
	/// The stage's constructor (thiscall, ret 8): allocates and constructs the camera (0x4C bytes, given the side flag) and
	/// the effect ring (0x3A0 bytes) with the stage as parent; neither pointer is kept.
	/// </summary>
	[Original(0x0040A430)]
	public static uint Construct(uint instance, uint parent, uint side, INativeMemory memory, IEndingStageHost host)
	{
		host.ConstructBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(Tag));
		uint camera = host.Allocate(0x4C);
		if (camera != 0)
			EndingCamera.Construct(camera, instance, side, memory, host);
		uint ring = host.Allocate(0x3A0);
		if (ring != 0)
			EndingEffectRing.Construct(ring, instance, memory, host);
		return instance;
	}
}

/// <summary>
/// The ending effect ring (vtable <c>0xAF2750</c>, 0x3A0 bytes): 32 rows of 0x1C bytes from +0x1C (two vectors and an
/// effect each, twelve filled) and a centre effect at +0x39C.
/// </summary>
public static class EndingEffectRing
{
	/// <summary>The ring's vtable.</summary>
	public const uint Vtable = 0x00AF2750;

	/// <summary>The global whose dword the ring copies to +4 on construction.</summary>
	public const uint Tag = 0x009A308C;

	/// <summary>The rodata table of the twelve row positions (three floats each).</summary>
	public const uint RowPositions = 0x008F9BA0;

	/// <summary>The rodata table of the twelve rows' second vectors (three dwords each).</summary>
	public const uint RowVectors = 0x008F9B00;

	/// <summary>The centre effect's position.</summary>
	public const uint CentrePosition = 0x008F9C30;

	/// <summary>The centre effect's second vector.</summary>
	public const uint CentreVector = 0x008F9C3C;

	/// <summary>The sprite of each row effect.</summary>
	public const int RowSprite = 0x65;

	/// <summary>The sprite of the centre effect.</summary>
	public const int CentreSprite = 0x2F;

	/// <summary>The flags every effect is created with.</summary>
	public const int EffectFlags = 0x40;

	/// <summary>The number of rows the constructor fills.</summary>
	public const int FilledRows = 12;

	/// <summary>The number of row effects the destructor releases.</summary>
	public const int Rows = 32;

	private const uint RowSize = 0x1C;
	private const uint FirstRow = 0x1C;
	private const uint Centre = 0x39C;

	/// <summary>
	/// The ring's deleting destructor: stores the vtable, releases the centre effect and the 32 row effects (+0x34 + 0x1C
	/// * k), runs the base destructor and frees the ring when bit 0 is set.
	/// </summary>
	[Original(0x0040A510)]
	public static void Delete(uint instance, int flags, INativeMemory memory, INativeObjectHost host) =>
		NativeObjects.Delete(instance, flags, self =>
		{
			memory.WriteUInt32(self, Vtable);
			NativeObjects.ReleaseChild(self, (int)Centre, memory);
			for (uint row = 0; row < Rows; row++)
				NativeObjects.ReleaseChild(self, (int)(FirstRow + 0x18 + RowSize * row), memory);
			host.DestroyBase(self);
		}, host);

	/// <summary>
	/// The ring's constructor (thiscall, ret 4): clears the rows, copies each of the twelve rows' two vectors from rodata and
	/// creates its effect, then creates the centre effect.
	/// </summary>
	[Original(0x0040AA28)]
	public static uint Construct(uint instance, uint parent, INativeMemory memory, IEndingStageHost host)
	{
		host.ConstructBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(Tag));
		host.FillMemory(instance + FirstRow, 0, (int)(RowSize * Rows));
		memory.WriteUInt32(instance + Centre, 0);
		for (uint row = 0; row < FilledRows; row++)
		{
			uint at = instance + FirstRow + RowSize * row;
			uint position = RowPositions + 12 * row;
			uint vector = RowVectors + 12 * row;
			for (uint k = 0; k < 12; k += 4)
				memory.WriteUInt32(at + k, memory.ReadUInt32(position + k));
			for (uint k = 0; k < 12; k += 4)
				memory.WriteUInt32(at + 12 + k, memory.ReadUInt32(vector + k));
			memory.WriteUInt32(at + 0x18, host.CreateEffect(position, vector, RowSprite, 1, EffectFlags));
		}

		memory.WriteUInt32(instance + Centre, host.CreateEffect(CentrePosition, CentreVector, CentreSprite, 1, EffectFlags));
		return instance;
	}
}
