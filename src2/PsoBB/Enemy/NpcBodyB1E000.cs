using System.Buffers.Binary;
using PsoBB.Core;

namespace PsoBB.Enemy;

/// <summary>
/// The NPC body with vtable <c>0x00B1E000</c> (derived from the <c>0x00606C28</c> object, built like
/// <see cref="NpcBodyB22960"/>) whose model and textures come from entry 0 of the shared loader at <c>0x00A73628</c>:
/// its constructor.
/// </summary>
public static class NpcBodyB1E000
{
	/// <summary>The vtable the constructor stores at +0.</summary>
	public const uint Vtable = 0x00B1E000;

	/// <summary>The global whose dword the constructor stores at +4 (image value <c>0x00A8E4CC</c>).</summary>
	public const uint TypeWordGlobal = 0x009C3F58;

	/// <summary>The global holding the shared model loader.</summary>
	public const uint LoaderGlobal = 0x00A73628;

	/// <summary>The motion table passed to <c>0x007AA624</c>.</summary>
	public const uint MotionTable = 0x009C3F5C;

	/// <summary>The body shape record passed to <c>0x00771160</c>.</summary>
	public const uint BodyShapeRecord = 0x009C3E8C;

	/// <summary>The value the constructor stores at <see cref="NpcBodyB22960.ParameterRecordOffset"/>.</summary>
	public const uint ParameterRecord = 0x009C3EB0;

	/// <summary>The collider table passed to <c>0x007B9A88</c>.</summary>
	public const uint ColliderTable = 0x009C3F00;

	/// <summary>The second argument passed to <c>0x007B9A88</c> with <see cref="ColliderTable"/>.</summary>
	public const uint ColliderCount = 2;

	/// <summary>
	/// The <c>0x00607594</c> constructor: runs the base constructor <c>0x00606C28</c>, stores <see cref="Vtable"/> and the
	/// type word, applies the spawn record, copies the position to the home, previous and current positions, runs vtable
	/// slot <c>0x164</c> with <c>(0, 1)</c>, takes the model (+0x34) and textures (+0x24) from entry 0 of the loader at
	/// <see cref="LoaderGlobal"/>, sets up the motion (<see cref="MotionTable"/>, the loader's dword at +0x430 and the
	/// sign-extended word at +0xB8), stores <see cref="ParameterRecord"/> at +0x358, applies the body shape, initializes the
	/// colliders (<see cref="ColliderTable"/>, <see cref="ColliderCount"/>), registers the field entity, updates the body
	/// center and copies it to +0x74. The original returns the object.
	/// </summary>
	/// <param name="instance">The object bytes (at least 0x360 bytes).</param>
	/// <param name="baseArg">The first argument (passed to the base constructor).</param>
	/// <param name="spawn">The second argument, the spawn record.</param>
	/// <param name="memory">Native memory holding the type word global, the loader global and the loader.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00607594)]
	public static void Construct(byte[] instance, uint baseArg, uint spawn, INativeMemory memory, INpcBodyB22960Host host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructBase(instance, baseArg);
		Write(instance, 0, Vtable);
		Write(instance, 4, memory.ReadUInt32(TypeWordGlobal));
		host.ApplySpawn(instance, spawn);
		instance.AsSpan(NpcBodyB22960.PositionOffset, 12).CopyTo(instance.AsSpan(NpcBodyB22960.HomePositionOffset));
		instance.AsSpan(NpcBodyB22960.HomePositionOffset, 12).CopyTo(instance.AsSpan(NpcBodyB22960.PreviousPositionOffset));
		instance.AsSpan(NpcBodyB22960.PreviousPositionOffset, 12).CopyTo(instance.AsSpan(NpcBodyB22960.CurrentPositionOffset));
		host.UpdateLevel(instance, 0, 1);
		Write(instance, NpcBodyB22960.ModelOffset, host.GetLoaderModel(memory.ReadUInt32(LoaderGlobal), 0));
		Write(instance, NpcBodyB22960.TexturesOffset, host.GetLoaderTextures(memory.ReadUInt32(LoaderGlobal), 0));
		uint loader = memory.ReadUInt32(LoaderGlobal);
		short flag = BinaryPrimitives.ReadInt16LittleEndian(instance.AsSpan(NpcBodyB22960.MotionFlagOffset));
		host.SetMotion(instance, MotionTable, memory.ReadUInt32(unchecked(loader + NpcBodyB22960.LoaderMotionOffset)), flag);
		Write(instance, NpcBodyB22960.ParameterRecordOffset, ParameterRecord);
		host.ApplyBodyShape(instance, BodyShapeRecord);
		host.InitializeColliders(instance, ColliderTable, ColliderCount);
		host.RegisterFieldEntity(instance);
		host.UpdateBodyCenter(instance);
		instance.AsSpan(NpcBodyB22960.CenterOffset, 12).CopyTo(instance.AsSpan(NpcBodyB22960.CenterCopyOffset));
	}

	private static void Write(byte[] instance, int offset, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(offset), value);
}
