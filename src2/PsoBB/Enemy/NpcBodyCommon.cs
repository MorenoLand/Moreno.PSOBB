using System.Buffers.Binary;
using PsoBB.Core;

namespace PsoBB.Enemy;

/// <summary>
/// The native callees an NPC body unit's model factory and release call: the allocator (<c>0x008581C5</c>), the BML
/// model loader (<c>0x005B7A84</c>) and the model's deleting destructor (<c>0x004066A8</c>).
/// </summary>
public interface INpcBodyModelHost
{
	/// <summary>Allocates <paramref name="size"/> bytes (<c>0x008581C5</c>) and returns the native address, or <c>0</c>.</summary>
	/// <param name="size">The number of bytes.</param>
	/// <returns>The allocation, or <c>0</c> when it failed.</returns>
	uint Allocate(int size);

	/// <summary>Constructs the model at <paramref name="model"/> from a BML descriptor (<c>0x005B7A84</c>, thiscall).</summary>
	/// <param name="model">The model allocation (<c>ecx</c>).</param>
	/// <param name="mode">The first argument (always <c>1</c> here).</param>
	/// <param name="descriptor">The native address of the BML descriptor.</param>
	/// <param name="argument3">The third argument (always <c>0</c> here).</param>
	/// <param name="argument4">The fourth argument (always <c>0</c> here).</param>
	/// <param name="argument5">The fifth argument (always <c>0</c> here).</param>
	void LoadModel(uint model, int mode, uint descriptor, int argument3, int argument4, int argument5);

	/// <summary>Runs the model's deleting destructor (<c>0x004066A8</c>, thiscall) with <paramref name="flags"/>.</summary>
	/// <param name="model">The model (<c>ecx</c>).</param>
	/// <param name="flags">The destructor flags (bit 0 frees the memory).</param>
	void DestroyModel(uint model, int flags);
}

/// <summary>
/// Code shared by the NPC body classes derived from the <c>0x00B1EAA0</c> base (constructor <c>0x00609010</c>,
/// destructor <c>0x00608FC0</c>), such as <see cref="EowNpcBody"/> and <see cref="EtwNpcBody"/>.
/// </summary>
public static class NpcBodyCommon
{
	/// <summary>Bytes a body model allocation takes.</summary>
	public const int ModelSize = 0x440;

	/// <summary>The offset, in a body model, of the pointer to its parts record.</summary>
	public const int ModelPartsOffset = 0x42C;

	/// <summary>The offset, in the parts record, of the word copied to the body's <see cref="PartsWordAOffset"/>.</summary>
	public const int PartsWordASource = 0x8;

	/// <summary>The offset, in the parts record, of the word copied to the body's <see cref="PartsWordBOffset"/>.</summary>
	public const int PartsWordBSource = 0xC;

	/// <summary>The body field that receives the parts record's word at +8.</summary>
	public const int PartsWordAOffset = 0x34;

	/// <summary>The body field that receives the parts record's word at +0xC.</summary>
	public const int PartsWordBOffset = 0x24;

	/// <summary>The body's position-like triple that the constructor copies three times.</summary>
	public const int SourceTripleOffset = 0x38;

	/// <summary>The first copy of the triple.</summary>
	public const int FirstCopyOffset = 0x2A4;

	/// <summary>The second copy of the triple (taken from the first copy).</summary>
	public const int SecondCopyOffset = 0x298;

	/// <summary>The third copy of the triple (taken from the second copy).</summary>
	public const int ThirdCopyOffset = 0x44;

	/// <summary>
	/// The body constructor shared by <c>0x0060A0A4</c> and <c>0x0060A388</c>: runs the <c>0x00B1EAA0</c> base constructor
	/// (<c>0x00609010</c>) with <paramref name="baseArg"/>, stores <paramref name="vtable"/> at +0 and the dword at
	/// <paramref name="typeWordGlobal"/> at +4, calls the setup routine <c>0x00786848</c> with <paramref name="setupArg"/>,
	/// copies the triple at +0x38 to +0x2A4, from there to +0x298 and from there to +0x44, loads +0x34 and +0x24 from the
	/// parts record of the model <paramref name="readModel"/> returns (+0x42C, words +8 and +0xC) and finishes with <c>0x00606BC8</c>.
	/// </summary>
	/// <param name="instance">The body object bytes.</param>
	/// <param name="vtable">The vtable stored at +0.</param>
	/// <param name="typeWordGlobal">The native global whose dword is stored at +4.</param>
	/// <param name="readModel">Reads the unit global holding the native address of the loaded body model (read after the setup call, as the original does).</param>
	/// <param name="baseArg">The constructor's first argument (passed to the base constructor).</param>
	/// <param name="setupArg">The constructor's second argument (passed to <c>0x00786848</c>).</param>
	/// <param name="memory">Native memory holding the type word, the model and its parts record.</param>
	/// <param name="constructBase">The base constructor <c>0x00609010</c>.</param>
	/// <param name="setup">The setup routine <c>0x00786848</c>.</param>
	/// <param name="finish">The finishing routine <c>0x00606BC8</c>.</param>
	public static void ConstructBody(byte[] instance, uint vtable, uint typeWordGlobal, Func<uint> readModel, uint baseArg, uint setupArg, INativeMemory memory,
		Action<byte[], uint> constructBase, Action<byte[], uint> setup, Action<byte[]> finish)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(readModel);
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(constructBase);
		ArgumentNullException.ThrowIfNull(setup);
		ArgumentNullException.ThrowIfNull(finish);
		constructBase(instance, baseArg);
		BinaryPrimitives.WriteUInt32LittleEndian(instance, vtable);
		BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(4), memory.ReadUInt32(typeWordGlobal));
		setup(instance, setupArg);
		instance.AsSpan(SourceTripleOffset, 12).CopyTo(instance.AsSpan(FirstCopyOffset));
		instance.AsSpan(FirstCopyOffset, 12).CopyTo(instance.AsSpan(SecondCopyOffset));
		instance.AsSpan(SecondCopyOffset, 12).CopyTo(instance.AsSpan(ThirdCopyOffset));
		uint parts = memory.ReadUInt32(unchecked(readModel() + ModelPartsOffset));
		BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(PartsWordAOffset), memory.ReadUInt32(unchecked(parts + PartsWordASource)));
		BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(PartsWordBOffset), memory.ReadUInt32(unchecked(parts + PartsWordBSource)));
		finish(instance);
	}

	/// <summary>
	/// The model factory shared by <c>0x0060A1A4</c> and <c>0x0060A488</c>: allocates <see cref="ModelSize"/> bytes and,
	/// when that succeeds, loads the model from <paramref name="descriptor"/> (<c>0x005B7A84</c> with
	/// <c>1, descriptor, 0, 0, 0</c>).
	/// </summary>
	/// <param name="descriptor">The native address of the BML descriptor.</param>
	/// <param name="host">The allocator and loader.</param>
	/// <returns>The model, or <c>0</c> when the allocation failed (the caller stores it in its unit global).</returns>
	public static uint CreateModel(uint descriptor, INpcBodyModelHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		uint model = host.Allocate(ModelSize);
		if (model == 0)
		{
			return 0;
		}
		host.LoadModel(model, 1, descriptor, 0, 0, 0);
		return model;
	}

	/// <summary>
	/// The deleting-destructor shape shared by the body classes: runs <paramref name="destroy"/> and frees the object
	/// (<c>0x005C2F74</c>) when bit 0 of <paramref name="flags"/> is set.
	/// </summary>
	/// <param name="instance">The body object bytes.</param>
	/// <param name="flags">The destructor flags.</param>
	/// <param name="destroy">The class's destructor.</param>
	/// <param name="free">The deallocator <c>0x005C2F74</c>.</param>
	public static void DeletingDestroy(byte[] instance, int flags, Action<byte[]> destroy, Action<byte[]> free)
	{
		ArgumentNullException.ThrowIfNull(destroy);
		ArgumentNullException.ThrowIfNull(free);
		destroy(instance);
		if ((flags & 1) != 0)
		{
			free(instance);
		}
	}
}
