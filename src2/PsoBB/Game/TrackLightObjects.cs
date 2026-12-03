using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the track light object (vtable <c>0x00B2F3B0</c> on the base <c>0x00B2F3A0</c>).</summary>
public interface ITrackLightHost : INativeObjectHost
{
	/// <summary>0x007BA1F0: the destructor of the object base the track light derives from (thiscall).</summary>
	void DestroyLightBase(uint instance);

	/// <summary>0x00645B00: returns the animation track record for a track index (cdecl, one argument); the record's +4 holds its length.</summary>
	uint GetTrackRecord(uint trackIndex);

	/// <summary>0x008304C8: selects the animation time for the next sample (stdcall, one float argument, ret 4).</summary>
	void SetTrackTime(float time);

	/// <summary>0x00645AE8: returns the animation object for a track index (cdecl, one argument).</summary>
	uint GetTrackObject(uint trackIndex);

	/// <summary>0x0082FACC: samples the animation object's position into <paramref name="position"/> (thiscall, <c>edx</c> = position, three pointers to stack records, ret 12).</summary>
	void SampleTrackObject(uint animation, Span<float> position);

	/// <summary>0x0082EBAC: adds the vector <paramref name="addend"/> to the three floats at <paramref name="target"/> (thiscall, <c>edx</c> = addend).</summary>
	void AddVector(uint target, ReadOnlySpan<float> addend);

	/// <summary>0x007A900C: returns the signed 16-bit difference <paramref name="to"/> - <paramref name="from"/> of two angles (cdecl, two arguments).</summary>
	int AngleDifference(int from, int to);

	/// <summary>0x008144B0: plays a positional sound (cdecl, five arguments: sound, source, position, two zeros); returns the sound handle.</summary>
	uint PlaySound(uint sound, uint source, uint position, uint third, uint fourth);

	/// <summary>0x00814664: sets a parameter of a playing sound (cdecl, three arguments).</summary>
	void SetSoundParameter(uint handle, int parameter, int value);

	/// <summary>0x0050981C: creates a light at a position (cdecl, three arguments); returns its handle.</summary>
	uint CreateLight(uint position, uint kind, uint size);

	/// <summary>0x0082DCBC: looks up the first trigonometric value of a 16-bit angle (<c>ecx</c> = angle); returns it in st(0).</summary>
	float Sine(int angle);

	/// <summary>0x0082DDD8: looks up the second trigonometric value of a 16-bit angle (<c>ecx</c> = angle); returns it in st(0).</summary>
	float Cosine(int angle);

	/// <summary>0x00508DB8: moves a light to the position record (thiscall, <c>ecx</c> = light, one pointer argument, ret 4).</summary>
	void SetLightPosition(uint light, ReadOnlySpan<float> position);
}

/// <summary>
/// The track light object: a vtable <c>0x00B2F3B0</c> task that follows an animation track (time at +0x90, speed at +0x94, track at +0x98,
/// sound variant at +0x9C), plays a sound inside a time window and keeps a light (+0xA8) orbiting its position at +0x38.
/// </summary>
public static class TrackLightObjects
{
	/// <summary>The vtable the destructor stores.</summary>
	public const uint Vtable = 0x00B2F3B0;

	/// <summary>The base vtable the base destructor stores.</summary>
	public const uint BaseVtable = 0x00B2F3A0;

	/// <summary>The table of track record indices (one dword per track).</summary>
	public const uint TrackRecordTable = 0x009355D4;

	/// <summary>The table of track object indices (one dword per track).</summary>
	public const uint TrackObjectTable = 0x009355C0;

	/// <summary>The global that enables the light (non-zero).</summary>
	public const uint LightEnabledGlobal = 0x00A8F3E4;

	private const uint TimeOffset = 0x90;
	private const uint SpeedOffset = 0x94;
	private const uint TrackOffset = 0x98;
	private const uint KindOffset = 0x9C;
	private const uint CounterOffset = 0xA0;
	private const uint CursorOffset = 0xA4;
	private const uint LightOffset = 0xA8;
	private const uint PositionOffset = 0x38;
	private const float TwoSeconds = 2.0f;
	private const float HalfScale = 0.5f;
	private const double FullTurn = 65536.0;

	/// <summary>The double at 0x00935538: 2π with a truncated mantissa.</summary>
	private static readonly double Circle = BitConverter.UInt64BitsToDouble(0x401921FB00000000);

	/// <summary>0x00644E4C deleting destructor (thiscall, ret 4): runs <see cref="Destroy"/> and frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	[Original(0x00644E4C)]
	public static void DeletingDestroy(uint instance, int flags, INativeMemory memory, ITrackLightHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		NativeObjects.Delete(instance, flags, address => Destroy(address, memory, host), host);
	}

	/// <summary>0x00644E70 destructor: stores the vtable, marks the light task at +0xA8 for release and clears the field, then runs the base destructor 0x007BA1F0.</summary>
	[Original(0x00644E70)]
	public static void Destroy(uint instance, INativeMemory memory, ITrackLightHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		NativeObjects.ReleaseChild(instance, (int)LightOffset, memory);
		host.DestroyLightBase(instance);
	}

	/// <summary>0x00644EE4 deleting destructor of the base (thiscall, ret 4): runs <see cref="DestroyBase"/> and frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	[Original(0x00644EE4)]
	public static void DeletingDestroyBase(uint instance, int flags, INativeMemory memory, ITrackLightHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		NativeObjects.Delete(instance, flags, address => DestroyBase(address, memory, host), host);
	}

	/// <summary>0x00644F08 destructor of the base: stores the base vtable and runs the task base destructor.</summary>
	[Original(0x00644F08)]
	public static void DestroyBase(uint instance, INativeMemory memory, ITrackLightHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		NativeObjects.Destroy(instance, BaseVtable, memory, host);
	}

	/// <summary>
	/// The 0x00644F58 position update: samples the track at the current time and two seconds later, stores the later position at +0x38 plus the
	/// earlier one, halves it, and turns the yaw at +0x60 towards the direction between the samples while easing the angular speeds at +0x5C and +0x64.
	/// Returns whether the later sample was still inside the track.
	/// </summary>
	[Original(0x00644F58)]
	public static bool UpdateTrackPosition(uint instance, INativeMemory memory, ITrackLightHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		Span<float> earlier = stackalloc float[3];
		Span<float> later = stackalloc float[3];
		int track = unchecked((int)memory.ReadUInt32(instance + TrackOffset));
		float time = ReadFloat(memory, instance + TimeOffset);
		SampleTrack(track, time, earlier, memory, host);
		bool inside = SampleTrack(unchecked((int)memory.ReadUInt32(instance + TrackOffset)), (float)(TwoSeconds + (double)ReadFloat(memory, instance + TimeOffset)), later, memory, host);
		for (uint k = 0; k < 3; k++)
			WriteFloat(memory, instance + PositionOffset + 4 * k, later[(int)k]);
		host.AddVector(instance + PositionOffset, earlier);

		double deltaX = (double)later[0] - earlier[0];
		double deltaZ = (double)later[2] - earlier[2];
		WriteFloat(memory, instance + 0x38, (float)(ReadFloat(memory, instance + 0x38) * (double)HalfScale));
		WriteFloat(memory, instance + 0x3C, (float)(ReadFloat(memory, instance + 0x3C) * (double)HalfScale));
		WriteFloat(memory, instance + 0x40, (float)(ReadFloat(memory, instance + 0x40) * (double)HalfScale));
		int yaw = Truncate(Math.Atan2(deltaX, deltaZ) * FullTurn / Circle);
		int turn = host.AngleDifference(unchecked((int)memory.ReadUInt32(instance + 0x60)), yaw);
		int speed = unchecked((int)memory.ReadUInt32(instance + 0x64));
		int swing = unchecked((int)memory.ReadUInt32(instance + 0x5C));
		memory.WriteUInt32(instance + 0x60, unchecked((uint)yaw));
		if (turn > 0x30)
		{
			if (swing > 0)
				swing = 0;
			swing = unchecked(swing - 0x40);
			if (swing < -0x200)
				swing = -0x200;
			speed = unchecked(speed + swing);
			if (speed < -0x3800)
				speed = -0x3800;
		}
		else if (turn < -0x30)
		{
			if (swing < 0)
				swing = 0;
			swing = unchecked(swing + 0x40);
			if (swing > 0x200)
				swing = 0x200;
			speed = unchecked(speed + swing);
			if (speed > 0x3800)
				speed = 0x3800;
		}
		else
		{
			swing = 0;
			if (speed > 0x100)
				speed = unchecked(speed - 0x100);
			else if (speed < -0x100)
				speed = unchecked(speed + 0x100);
			else
				speed = 0;
		}

		memory.WriteUInt32(instance + 0x64, unchecked((uint)speed));
		memory.WriteUInt32(instance + 0x5C, unchecked((uint)swing));
		return inside;
	}

	/// <summary>
	/// The 0x006450D4 track sampler (<c>eax</c> = track index, <c>edx</c> = position output, st(0) = time): clamps the time to the track length
	/// (the unsigned length minus one), selects it and samples the track object into <paramref name="position"/>. Returns false when the time was clamped.
	/// </summary>
	[Original(0x006450D4)]
	public static bool SampleTrack(int track, float time, Span<float> position, INativeMemory memory, ITrackLightHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint record = host.GetTrackRecord(memory.ReadUInt32(TrackRecordTable + 4 * unchecked((uint)track)));
		int last = unchecked((int)memory.ReadUInt32(record + 4) - 1);
		double limit = (double)last + (last < 0 ? 4294967296.0f : 0.0f);
		bool inside = true;
		if (time > limit)
		{
			time = (float)limit;
			inside = false;
		}

		host.SetTrackTime(time);
		uint animation = host.GetTrackObject(memory.ReadUInt32(TrackObjectTable + 4 * unchecked((uint)track)));
		host.SampleTrackObject(animation, position);
		return inside;
	}

	/// <summary>
	/// The 0x00645164 update (vtable slot 1): advances the time by the speed, updates the track position (releasing the task when the track ended),
	/// plays the sound during the time window of tracks 1 and 2, and, while the light global is set, steps the counters and keeps the light orbiting.
	/// </summary>
	[Original(0x00645164)]
	public static void Update(uint instance, INativeMemory memory, ITrackLightHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		WriteFloat(memory, instance + TimeOffset, (float)((double)ReadFloat(memory, instance + TimeOffset) + ReadFloat(memory, instance + SpeedOffset)));
		if (!UpdateTrackPosition(instance, memory, host))
			memory.WriteUInt16(instance + 8, (ushort)(memory.ReadUInt16(instance + 8) | 1));

		uint track = memory.ReadUInt32(instance + TrackOffset);
		double now = ReadFloat(memory, instance + TimeOffset);
		if ((track == 1 && now >= 15.5 && now <= 35.5) || (track == 2 && now >= 15.0 && now <= 35.0))
		{
			uint variant = memory.ReadUInt32(instance + KindOffset);
			if (variant == 4)
				host.PlaySound(0x419, instance, instance + PositionOffset, 0, 0);
			else if (variant != 0)
				host.PlaySound(0x418, instance, instance + PositionOffset, 0, 0);
			else
			{
				uint handle = host.PlaySound(0x418, instance, instance + PositionOffset, 0, 0);
				host.SetSoundParameter(handle, -0x200, 0);
			}
		}

		if (memory.ReadUInt32(LightEnabledGlobal) == 0)
			return;
		int counter = unchecked((int)memory.ReadUInt32(instance + CounterOffset));
		int stepped = unchecked(counter - 10);
		memory.WriteUInt32(instance + CounterOffset, unchecked((uint)(stepped < 0 ? counter + 0xF6 : stepped)));
		int cursor = unchecked((int)memory.ReadUInt32(instance + CursorOffset) + 1);
		memory.WriteUInt32(instance + CursorOffset, cursor >= 0x28 ? 0u : unchecked((uint)cursor));
		uint light = memory.ReadUInt32(instance + LightOffset);
		if (light == 0)
		{
			light = host.CreateLight(instance + PositionOffset, 0x8A, 0x40);
			memory.WriteUInt32(instance + LightOffset, light);
		}

		if (light == 0)
			return;
		float radius = memory.ReadUInt32(instance + KindOffset) == 0 ? 20.0f : 10.0f;
		Span<float> position =
		[
			ReadFloat(memory, instance + PositionOffset),
			ReadFloat(memory, instance + PositionOffset + 4),
			ReadFloat(memory, instance + PositionOffset + 8),
		];
		int angle = unchecked((int)memory.ReadUInt32(instance + 0x60));
		position[0] = (float)((double)position[0] - host.Sine(angle) * (double)radius);
		position[2] = (float)(host.Cosine(unchecked((int)memory.ReadUInt32(instance + 0x60))) * -(double)radius + position[2]);
		host.SetLightPosition(memory.ReadUInt32(instance + LightOffset), position);
	}

	private static float ReadFloat(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	private static void WriteFloat(INativeMemory memory, uint address, float value) => memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));

	/// <summary>The x87 truncating store: NaN and values outside the 32-bit range give the integer indefinite 0x80000000.</summary>
	private static int Truncate(double value) => double.IsNaN(value) || value >= 2147483648.0 || value <= -2147483649.0 ? int.MinValue : (int)value;
}
