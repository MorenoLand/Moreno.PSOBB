using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the third proximity cue (<see cref="ProximityCueThirdObject"/>): its constructor, resource loader and resource release.</summary>
public interface IProximityCueThirdHost : INativeObjectHost
{
	/// <summary>0x007BA278: the field entity constructor (thiscall, one argument, ret 4).</summary>
	void ConstructEntity(uint instance, uint parent);

	/// <summary>Calls the function at <paramref name="function"/> with the object in <c>ecx</c> and the given stack arguments in parameter order; returns <c>eax</c>.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x005B8610: the model of archive entry <paramref name="index"/> (thiscall on the archive, ret 4).</summary>
	uint GetArchiveModel(uint archive, uint index);

	/// <summary>0x005B8624: the texture list of archive entry <paramref name="index"/> (thiscall on the archive, ret 4).</summary>
	uint GetArchiveTextures(uint archive, uint index);

	/// <summary>0x004066A8: the deleting destructor of a model archive (thiscall, flags 1, ret 4).</summary>
	void DeleteArchive(uint archive);

	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl operator new); zero on failure.</summary>
	uint New(int size);

	/// <summary>0x005B7A84: constructs the model archive at <paramref name="archive"/> from a loader record (thiscall, five arguments; the last three are zero, ret 0x14).</summary>
	void LoadBml(uint archive, uint mode, uint record);

	/// <summary>0x0066F3D4: creates the object held in 0x00A8F970 from a model (cdecl, mode, model and count); returns it.</summary>
	uint CreateAnimator(uint mode, uint model, uint count);
}

/// <summary>The third proximity cue (vtable <c>0x00B32F30</c>, the <c>fe_obj_komo</c> archive in <c>0x00A8F96C</c>): its constructor, resource loader and resource release.</summary>
public static class ProximityCueThirdObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B32F30;

	/// <summary>The vtable slot 5 the constructor passes the set data record to.</summary>
	public const uint SpawnSlotAddress = 0x00B32F44;

	/// <summary>The global the constructor stores at +4.</summary>
	public const uint DescriptorGlobal = 0x009C8124;

	/// <summary>The model archive of the cue.</summary>
	public const uint ArchiveGlobal = 0x00A8F96C;

	/// <summary>The animator object created from the archive model, and the tag it was last set for.</summary>
	public const uint AnimatorGlobal = 0x00A8F970, TagGlobal = 0x00A8F974;

	/// <summary>The loader record of the archive.</summary>
	public const uint LoaderRecord = 0x009C8114;

	/// <summary>
	/// The 0x0065C844 constructor (thiscall, task list and set data record, ret 8): runs the field entity constructor, stores the vtable and descriptor, passes the record to
	/// the vtable slot 5, takes the model (+0x34) and texture list (+0x24) of archive entry 0 and clears the sound value (+0x90). Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The task list.</param>
	/// <param name="record">The set data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0065C844)]
	public static uint Construct(uint instance, uint parent, uint record, INativeMemory memory, IProximityCueThirdHost host)
	{
		host.ConstructEntity(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(DescriptorGlobal));
		host.CallVirtual(instance, memory.ReadUInt32(SpawnSlotAddress), [record]);
		memory.WriteUInt32(instance + 0x34, host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), 0));
		memory.WriteUInt32(instance + 0x24, host.GetArchiveTextures(memory.ReadUInt32(ArchiveGlobal), 0));
		memory.WriteUInt32(instance + 0x90, 0);
		return instance;
	}

	/// <summary>The 0x0065C8E0 release: destroys the animator through its first virtual (flags 1) and the archive, clears both globals and the tag.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065C8E0)]
	public static void ReleaseResources(INativeMemory memory, IProximityCueThirdHost host)
	{
		uint animator = memory.ReadUInt32(AnimatorGlobal);
		if (animator != 0)
		{
			host.CallVirtual(animator, memory.ReadUInt32(memory.ReadUInt32(animator)), [1]);
			memory.WriteUInt32(AnimatorGlobal, 0);
		}

		uint archive = memory.ReadUInt32(ArchiveGlobal);
		if (archive != 0)
		{
			host.DeleteArchive(archive);
			memory.WriteUInt32(ArchiveGlobal, 0);
		}

		memory.WriteUInt32(TagGlobal, 0);
	}

	/// <summary>
	/// The 0x0065C924 loader: allocates 0x440 bytes and, when that works, constructs the archive from the loader record (mode 1); stores it (zero on failure), clears the tag and
	/// animator globals and creates the animator from the archive's entry 0 model.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065C924)]
	public static void LoadResources(INativeMemory memory, IProximityCueThirdHost host)
	{
		uint block = host.New(0x440);
		if (block != 0)
			host.LoadBml(block, 1, LoaderRecord);
		memory.WriteUInt32(ArchiveGlobal, block);
		memory.WriteUInt32(TagGlobal, 0);
		memory.WriteUInt32(AnimatorGlobal, 0);
		uint model = host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), 0);
		memory.WriteUInt32(AnimatorGlobal, host.CreateAnimator(1, model, 0));
	}
}
