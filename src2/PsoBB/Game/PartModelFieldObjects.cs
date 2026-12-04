using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The native callees of the part model field objects (<see cref="PartModelFieldObjects"/>) at <c>0x0064D9AC..0x0064E97C</c>:
/// three sibling field entities on the base constructor <c>0x0064DF84</c> that draw one archive model and burst into two effects.
/// </summary>
public interface IPartModelFieldHost
{
	/// <summary>0x005CABA4: allocates <paramref name="size"/> bytes (cdecl); zero on failure.</summary>
	uint Allocate(int size);

	/// <summary>0x00770748: the task entity base constructor, given the parent (thiscall, one argument, ret 4).</summary>
	void ConstructTaskEntity(uint instance, uint parent);

	/// <summary>0x0061120C: constructs the ambient fade object embedded in the entity (thiscall).</summary>
	void ConstructAmbientFade(uint fade);

	/// <summary>0x00611408: resets the ambient fade object (thiscall).</summary>
	void ResetAmbientFade(uint fade);

	/// <summary>Calls the vtable slot target <paramref name="function"/> with the object in <c>ecx</c> and one stack argument (ret 4).</summary>
	void CallVirtual(uint instance, uint function, uint argument);

	/// <summary>Calls the vtable slot target <paramref name="function"/> with the object in <c>ecx</c> and two stack arguments (ret 8); the float it leaves in <c>st0</c> is dropped.</summary>
	void CallVirtual(uint instance, uint function, uint first, uint second);

	/// <summary>0x005B8610: the model of archive entry <paramref name="index"/> (thiscall on the archive, ret 4).</summary>
	uint GetArchiveModel(uint archive, int index);

	/// <summary>0x007B9A88: initializes the collider set from a template table (thiscall, ret 8).</summary>
	void InitializeColliders(uint instance, uint table, int count);

	/// <summary>0x007B4F54: registers the object in the field entity table (thiscall).</summary>
	void RegisterFieldEntity(uint instance);

	/// <summary>0x0050B7A4: plays sound <paramref name="sound"/> at the position vector (cdecl, three arguments).</summary>
	void PlaySound(uint position, uint sound, uint flags);

	/// <summary>0x006441F4: constructs an effect object with its 19 parameter dwords (thiscall, ret 8).</summary>
	void ConstructEffect(uint effect, uint parent, ReadOnlySpan<uint> parameters);

	/// <summary>0x00807E78: the current area index (cdecl).</summary>
	uint GetCurrentArea();

	/// <summary>0x00814298: plays sound <paramref name="sound"/> at the position vector (cdecl, four arguments).</summary>
	void PlaySoundAtPosition(uint sound, uint position, uint third, uint fourth);

	/// <summary>0x007B5038: applies a two-word table record to the object (thiscall, ret 4).</summary>
	void ApplyTableRecord(uint instance, ReadOnlySpan<byte> record);

	/// <summary>0x008003E0: broadcasts and dispatches a subcommand record (<c>ecx</c> points at the record).</summary>
	void DispatchSubcommand(ReadOnlySpan<byte> record);

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	void BindTextureList(uint list);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	void TranslateByVector(uint vector);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x0082FA0C: scales a matrix by three raw float words (matrix in <c>ecx</c>, ret 12); a null matrix means the stack head.</summary>
	void ScaleMatrix(uint matrix, uint x, uint y, uint z);

	/// <summary>0x0082E8E4: exchanges the draw state word at <c>0x00ACBF20</c> with <paramref name="value"/> and returns the previous word (cdecl).</summary>
	uint ExchangeDrawState(uint value);

	/// <summary>0x0082E760: draws a model record through the second draw path (cdecl, one argument).</summary>
	void DrawModelRecordSecondPath(uint record);

	/// <summary>0x00805CC4: draws a model record plainly (cdecl, one argument).</summary>
	void DrawModelRecord(uint record);

	/// <summary>Calls the draw hook <paramref name="hook"/> (cdecl) with the model record and a phase of 0 (before) or 1 (after).</summary>
	void CallDrawHook(uint hook, uint record, uint phase);

	/// <summary>0x0061CDB0: the debug trace nullsub (cdecl, three arguments).</summary>
	void DebugTrace(uint first, uint second, uint third);

	/// <summary>0x0064E97C: the constructor of the third part model object (thiscall, ret 8): parent task, then constructor argument.</summary>
	void ConstructThird(uint instance, uint parent, uint argument);
}

/// <summary>
/// The part model field objects on the vtables <c>0x00B30A60</c> and <c>0x00B30BC0</c> (and a third on the same base): field entities on the
/// vtable <c>0x00B25C20</c> base that draw an archive model and, once broken, play two sounds and spawn two effects.
/// </summary>
public static class PartModelFieldObjects
{
	/// <summary>The vtable the base constructor leaves while it runs.</summary>
	public const uint BaseVtable = 0x00B25C20;

	/// <summary>The vtable of the first part model object.</summary>
	public const uint FirstVtable = 0x00B30A60;

	/// <summary>The vtable of the second part model object.</summary>
	public const uint SecondVtable = 0x00B30BC0;

	/// <summary>The global holding the parent task passed to the constructors.</summary>
	public const uint ParentTaskGlobal = 0x00ACA350;

	/// <summary>The global holding the model archive.</summary>
	public const uint ModelArchiveGlobal = 0x00A8F604;

	/// <summary>The global holding the texture list of the model archive.</summary>
	public const uint TextureListGlobal = 0x00A8F600;

	/// <summary>The global holding the first effect's 19-dword parameter template.</summary>
	public const uint FirstEffectTemplateGlobal = 0x00A8F60C;

	/// <summary>The global holding the second effect's 19-dword parameter template.</summary>
	public const uint SecondEffectTemplateGlobal = 0x00A8F608;

	/// <summary>The global holding the draw hook (a function pointer, or zero).</summary>
	public const uint DrawHookGlobal = 0x00A8F5E8;

	/// <summary>The global holding the draw state word set while the second draw path runs.</summary>
	public const uint DrawStateGlobal = 0x00A8F5EC;

	/// <summary>The global the second draw path clears before it runs.</summary>
	public const uint DrawClearedGlobal = 0x00A8F5F8;

	/// <summary>The global that selects the plain draw path when it is nonzero.</summary>
	public const uint PlainDrawGlobal = 0x00A8F5FC;

	/// <summary>The class id the base constructor stores.</summary>
	public const uint BaseClassIdGlobal = 0x009C7794;

	/// <summary>The class id the first object stores.</summary>
	public const uint FirstClassIdGlobal = 0x009C7798;

	/// <summary>The class id the second object stores.</summary>
	public const uint SecondClassIdGlobal = 0x009C779C;

	/// <summary>The collider template table passed to the collider initializer.</summary>
	public const uint ColliderTemplate = 0x009C77AC;

	/// <summary>The float added to the height at <c>+0x78</c> by the constructors.</summary>
	public const uint HeightOffsetGlobal = 0x009C77B0;

	/// <summary>The float the base constructor compares the word at <c>+0x68</c> against.</summary>
	public const uint ThresholdGlobal = 0x009367F0;

	/// <summary>The table of break sounds by area.</summary>
	public const uint AreaSoundTable = 0x009366C0;

	/// <summary>The table of the entity word pairs.</summary>
	public const uint EntityTableGlobal = 0x00AB02BC;

	/// <summary>The offset of the word that is 1 once the object has broken.</summary>
	public const uint StateOffset = 0x32E;

	private const uint TechniqueResultGlobal = 0x00936804;
	private const uint FirstActivationResultGlobal = 0x00936800;
	private const uint SecondActivationResultGlobal = 0x009367E4;
	private const uint ThirdActivationResultGlobal = 0x009367E0;
	private const int ObjectSize = 0x370;

	/// <summary>
	/// The 0x0064D9AC technique damage handler (ret 0x18): for the kinds 0 to 4 and 0x13 runs the vtable slot at +0x5C with 0 and 1.0f, then returns the
	/// float at <c>0x00936804</c>.
	/// </summary>
	[Original(0x0064D9AC)]
	public static float HandleTechniqueDamage(uint instance, uint kind, INativeMemory memory, IPartModelFieldHost host)
	{
		if (kind is 0 or 1 or 2 or 3 or 4 or 0x13)
			host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + 0x5C), 0, 0x3F800000);
		return BitConverter.UInt32BitsToSingle(memory.ReadUInt32(TechniqueResultGlobal));
	}

	/// <summary>The 0x0064D9E4 activation of the first object (ret 8): marks the entity's table slot active and applies the record; returns the float at <c>0x00936800</c>.</summary>
	[Original(0x0064D9E4)]
	public static float RecordFirstActivation(uint instance, INativeMemory memory, IPartModelFieldHost host)
	{
		RecordActivation(instance, false, memory, host);
		return BitConverter.UInt32BitsToSingle(memory.ReadUInt32(FirstActivationResultGlobal));
	}

	/// <summary>The 0x0064E0DC activation of the second object (ret 8): like <see cref="RecordFirstActivation"/>, then broadcasts subcommand 0x67; returns the float at <c>0x009367E4</c>.</summary>
	[Original(0x0064E0DC)]
	public static float BroadcastSecondActivation(uint instance, INativeMemory memory, IPartModelFieldHost host)
	{
		RecordActivation(instance, true, memory, host);
		return BitConverter.UInt32BitsToSingle(memory.ReadUInt32(SecondActivationResultGlobal));
	}

	/// <summary>The 0x0064E5B4 activation of the third object (ret 8): the same steps as <see cref="RecordFirstActivation"/>; returns the float at <c>0x009367E0</c>.</summary>
	[Original(0x0064E5B4)]
	public static float RecordThirdActivation(uint instance, INativeMemory memory, IPartModelFieldHost host)
	{
		RecordActivation(instance, false, memory, host);
		return BitConverter.UInt32BitsToSingle(memory.ReadUInt32(ThirdActivationResultGlobal));
	}

	private static void RecordActivation(uint instance, bool dispatch, INativeMemory memory, IPartModelFieldHost host)
	{
		ushort id = memory.ReadUInt16(instance + 0x1C);
		uint entity = memory.ReadUInt32(instance + 0x80);
		if (id < 0x1000 || entity == 0)
			return;

		int index = (short)memory.ReadUInt16(entity + 4);
		if (index < 0 || index > 0xB9F)
			return;

		uint slot = memory.ReadUInt32(EntityTableGlobal) + (uint)index * 4;
		ushort second = memory.ReadUInt16(slot + 2);
		memory.WriteUInt16(slot, 1);
		memory.WriteUInt16(slot + 2, second);
		host.ApplyTableRecord(instance, [1, 0, (byte)second, (byte)(second >> 8)]);
		if (!dispatch)
			return;

		byte[] record = new byte[16];
		record[0] = 0x67;
		record[1] = 4;
		BitConverter.TryWriteBytes(record.AsSpan(2), memory.ReadUInt16(instance + 0x1C));
		BitConverter.TryWriteBytes(record.AsSpan(4), memory.ReadUInt32(0x00AAFCA0));
		BitConverter.TryWriteBytes(record.AsSpan(8), memory.ReadUInt32(instance + 0x84));
		BitConverter.TryWriteBytes(record.AsSpan(12), memory.ReadUInt32(0x00A9C4F4));
		host.DispatchSubcommand(record);
	}

	/// <summary>
	/// The 0x0064DAD0 draw (model record in <c>eax</c>, position vector in <c>edx</c>, rotation block in <c>ecx</c>): draws the record under the position and the yaw at +4 of
	/// the block, through the second draw path (with the draw hook around it) or, when <c>0x00A8F5FC</c> is set, scaled by 0.85 and plain.
	/// </summary>
	[Original(0x0064DAD0)]
	public static void DrawModelPart(uint model, uint position, uint rotationBlock, INativeMemory memory, IPartModelFieldHost host)
	{
		host.BindTextureList(memory.ReadUInt32(TextureListGlobal));
		host.PushMatrix();
		host.TranslateByVector(position);
		host.RotateMatrixY(0, memory.ReadUInt32(rotationBlock + 4));
		if (memory.ReadUInt32(PlainDrawGlobal) == 0)
		{
			uint hook = memory.ReadUInt32(DrawHookGlobal);
			if (hook != 0)
				host.CallDrawHook(hook, model, 0);

			uint state = memory.ReadUInt32(DrawStateGlobal);
			memory.WriteUInt32(DrawClearedGlobal, 0);
			uint previous = host.ExchangeDrawState(state);
			host.DrawModelRecordSecondPath(model);
			host.ExchangeDrawState(previous);

			hook = memory.ReadUInt32(DrawHookGlobal);
			if (hook != 0)
				host.CallDrawHook(hook, model, 1);
		}
		else
		{
			host.ScaleMatrix(0, 0x3F59999A, 0x3F59999A, 0x3F59999A);
			host.DrawModelRecord(model);
		}

		host.PopMatrix();
	}

	/// <summary>The 0x0064DA98 draw of the first object: when the model archive is loaded and the object has not broken, draws the model at +0x34 under +0x38 and the rotation block at +0x5C.</summary>
	[Original(0x0064DA98)]
	public static void DrawFirst(uint instance, INativeMemory memory, IPartModelFieldHost host) => DrawIfIntact(instance, memory, host);

	/// <summary>The 0x0064E0B0 draw of the second object: the same steps as <see cref="DrawFirst"/>.</summary>
	[Original(0x0064E0B0)]
	public static void DrawSecond(uint instance, INativeMemory memory, IPartModelFieldHost host) => DrawIfIntact(instance, memory, host);

	private static void DrawIfIntact(uint instance, INativeMemory memory, IPartModelFieldHost host)
	{
		if (memory.ReadUInt32(ModelArchiveGlobal) != 0 && (short)memory.ReadUInt16(instance + StateOffset) == 0)
			DrawModelPart(memory.ReadUInt32(instance + 0x34), instance + 0x38, instance + 0x5C, memory, host);
	}

	/// <summary>
	/// The 0x0064DE10 break sound: looks up the sound of the current area and plays it at the object's position when it is not zero.
	/// The area index is not range checked.
	/// </summary>
	[Original(0x0064DE10)]
	public static void PlayAreaSound(uint instance, INativeMemory memory, IPartModelFieldHost host)
	{
		uint sound = memory.ReadUInt32(AreaSoundTable + host.GetCurrentArea() * 4);
		if (sound != 0)
			host.PlaySoundAtPosition(sound, instance + 0x38, 0, 0);
	}

	/// <summary>The 0x0064E080 trace: sends the object's link word and its position to the debug trace nullsub.</summary>
	[Original(0x0064E080)]
	public static void TraceObject(uint instance, INativeMemory memory, IPartModelFieldHost host)
	{
		host.DebugTrace(0x130020, 0x9307B0, memory.ReadUInt32(instance + 0x84));
		host.DebugTrace(instance + 0x38, 0x42200000, 0x9FF9F0);
	}

	/// <summary>The 0x0064DB78 burst of the first object: unless it is already broken, plays two sounds, spawns the two effects at its position and plays the area sound.</summary>
	[Original(0x0064DB78)]
	public static void SpawnFirstEffects(uint instance, INativeMemory memory, IPartModelFieldHost host) => SpawnEffects(instance, memory, host);

	/// <summary>The 0x0064E1D0 burst of the second object: the same steps as <see cref="SpawnFirstEffects"/>.</summary>
	[Original(0x0064E1D0)]
	public static void SpawnSecondEffects(uint instance, INativeMemory memory, IPartModelFieldHost host) => SpawnEffects(instance, memory, host);

	/// <summary>The 0x0064E668 burst of the third object: the same steps as <see cref="SpawnFirstEffects"/>.</summary>
	[Original(0x0064E668)]
	public static void SpawnThirdEffects(uint instance, INativeMemory memory, IPartModelFieldHost host) => SpawnEffects(instance, memory, host);

	private static void SpawnEffects(uint instance, INativeMemory memory, IPartModelFieldHost host)
	{
		if ((short)memory.ReadUInt16(instance + StateOffset) == 1)
			return;

		uint[] first = ReadTemplate(FirstEffectTemplateGlobal, memory);
		uint[] second = ReadTemplate(SecondEffectTemplateGlobal, memory);

		first[3] = memory.ReadUInt32(instance + 0x38);
		first[4] = memory.ReadUInt32(instance + 0x3C);
		first[5] = memory.ReadUInt32(instance + 0x40);
		first[14] = memory.ReadUInt32(instance + 0x3C);
		first[16] = host.GetArchiveModel(memory.ReadUInt32(ModelArchiveGlobal), 2);
		first[17] = memory.ReadUInt32(TextureListGlobal);

		second[3] = memory.ReadUInt32(instance + 0x38);
		second[4] = memory.ReadUInt32(instance + 0x3C);
		second[5] = memory.ReadUInt32(instance + 0x40);
		second[14] = memory.ReadUInt32(instance + 0x3C);
		second[16] = host.GetArchiveModel(memory.ReadUInt32(ModelArchiveGlobal), 0);
		second[17] = memory.ReadUInt32(TextureListGlobal);

		host.PlaySound(instance + 0x38, 0x45, 0x40);
		host.PlaySound(instance + 0x38, 0x46, 0x40);

		uint effect = host.Allocate(0x234);
		if (effect != 0)
			host.ConstructEffect(effect, memory.ReadUInt32(ParentTaskGlobal), first);

		effect = host.Allocate(0x234);
		if (effect != 0)
			host.ConstructEffect(effect, memory.ReadUInt32(ParentTaskGlobal), second);

		PlayAreaSound(instance, memory, host);
	}

	private static uint[] ReadTemplate(uint global, INativeMemory memory)
	{
		uint template = memory.ReadUInt32(global);
		uint[] words = new uint[19];
		for (uint index = 0; index < words.Length; index++)
			words[index] = memory.ReadUInt32(template + index * 4);
		return words;
	}

	/// <summary>
	/// The 0x0064DF84 base constructor (ret 8): runs the task entity constructor and the constructor argument slot (vtable +0x14), then sets the
	/// ambient fade, the effect ranges at +0x33C, the flag at +0x368 (the word at +0x68 above the threshold) and the entity flags. Returns the object.
	/// </summary>
	[Original(0x0064DF84)]
	public static uint ConstructBase(uint instance, uint parent, uint argument, INativeMemory memory, IPartModelFieldHost host)
	{
		host.ConstructTaskEntity(instance, parent);
		memory.WriteUInt32(instance, BaseVtable);
		host.ConstructAmbientFade(instance + 0x348);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(BaseClassIdGlobal));
		host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + 0x14), argument);

		float value = BitConverter.UInt32BitsToSingle(memory.ReadUInt32(instance + 0x68));
		float threshold = BitConverter.UInt32BitsToSingle(memory.ReadUInt32(ThresholdGlobal));
		memory.WriteUInt32(instance + 0x33C, 0x43C80000);
		memory.WriteUInt32(instance + 0x340, 0x41200000);
		memory.WriteUInt32(instance + 0x344, 0x43C80000);
		memory.WriteUInt32(instance + 0x368, value > threshold ? 1u : 0u);
		host.ResetAmbientFade(instance + 0x348);

		uint flags = memory.ReadUInt32(instance + 0x30) | 0x60000000;
		memory.WriteUInt32(instance + 0x364, 0x43960000);
		memory.WriteUInt32(instance + 0x36C, 0);
		memory.WriteUInt16(instance + StateOffset, 0);
		memory.WriteUInt32(instance + 0x30, flags);
		return instance;
	}

	/// <summary>The 0x0064DEB4 constructor of the first object (ret 8): the base constructor, vtable <see cref="FirstVtable"/>, the archive model, colliders, registration and the position copies.</summary>
	[Original(0x0064DEB4)]
	public static uint ConstructFirst(uint instance, uint parent, uint argument, INativeMemory memory, IPartModelFieldHost host) =>
		ConstructPart(instance, parent, argument, FirstVtable, FirstClassIdGlobal, memory, host);

	/// <summary>The 0x0064E4E4 constructor of the second object (ret 8): the same steps as <see cref="ConstructFirst"/> with vtable <see cref="SecondVtable"/>.</summary>
	[Original(0x0064E4E4)]
	public static uint ConstructSecond(uint instance, uint parent, uint argument, INativeMemory memory, IPartModelFieldHost host) =>
		ConstructPart(instance, parent, argument, SecondVtable, SecondClassIdGlobal, memory, host);

	private static uint ConstructPart(uint instance, uint parent, uint argument, uint vtable, uint classIdGlobal, INativeMemory memory, IPartModelFieldHost host)
	{
		ConstructBase(instance, parent, argument, memory, host);
		memory.WriteUInt32(instance, vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(classIdGlobal));
		memory.WriteUInt32(instance + 0x34, host.GetArchiveModel(memory.ReadUInt32(ModelArchiveGlobal), 1));
		host.InitializeColliders(instance, ColliderTemplate, 1);
		host.RegisterFieldEntity(instance);

		memory.WriteUInt32(instance + 0x74, memory.ReadUInt32(instance + 0x38));
		memory.WriteUInt32(instance + 0x78, memory.ReadUInt32(instance + 0x3C));
		memory.WriteUInt32(instance + 0x7C, memory.ReadUInt32(instance + 0x40));
		memory.WriteUInt32(instance + 0x300, memory.ReadUInt32(instance + 0x38));
		memory.WriteUInt32(instance + 0x304, memory.ReadUInt32(instance + 0x3C));
		memory.WriteUInt32(instance + 0x308, memory.ReadUInt32(instance + 0x40));
		float height = BitConverter.UInt32BitsToSingle(memory.ReadUInt32(instance + 0x78));
		float offset = BitConverter.UInt32BitsToSingle(memory.ReadUInt32(HeightOffsetGlobal));
		memory.WriteUInt32(instance + 0x78, BitConverter.SingleToUInt32Bits((float)((double)height + offset)));
		return instance;
	}

	/// <summary>The 0x0064DE38 factory of the first object (cdecl, one argument): allocates 0x370 bytes and constructs it under the parent task; returns zero when the allocation fails.</summary>
	[Original(0x0064DE38)]
	public static uint CreateFirst(uint argument, INativeMemory memory, IPartModelFieldHost host)
	{
		uint instance = host.Allocate(ObjectSize);
		if (instance == 0)
			return 0;
		ConstructFirst(instance, memory.ReadUInt32(ParentTaskGlobal), argument, memory, host);
		return instance;
	}

	/// <summary>The 0x0064E468 factory of the second object: the same steps as <see cref="CreateFirst"/> with <see cref="ConstructSecond"/>.</summary>
	[Original(0x0064E468)]
	public static uint CreateSecond(uint argument, INativeMemory memory, IPartModelFieldHost host)
	{
		uint instance = host.Allocate(ObjectSize);
		if (instance == 0)
			return 0;
		ConstructSecond(instance, memory.ReadUInt32(ParentTaskGlobal), argument, memory, host);
		return instance;
	}

	/// <summary>The 0x0064E900 factory of the third object: the same steps as <see cref="CreateFirst"/> with the constructor at 0x0064E97C.</summary>
	[Original(0x0064E900)]
	public static uint CreateThird(uint argument, INativeMemory memory, IPartModelFieldHost host)
	{
		uint instance = host.Allocate(ObjectSize);
		if (instance == 0)
			return 0;
		host.ConstructThird(instance, memory.ReadUInt32(ParentTaskGlobal), argument);
		return instance;
	}
}
