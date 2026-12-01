using System.Buffers.Binary;
using PsoBB.Core;

namespace PsoBB.Enemy;

/// <summary>
/// The <c>n_etw</c> NPC body (vtable <c>0x00B1FA60</c>, derived from the <c>0x00B1EAA0</c> body base) and its unit's
/// shared body model (<c>bm_n_etw_i_body.bml</c>, descriptor <c>0x009C41B8</c>) held at <c>0x00A8E7E8</c>.
/// </summary>
public static class EtwNpcBody
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B1FA60;

	/// <summary>The global whose dword the constructor stores at +4.</summary>
	public const uint TypeWordGlobal = 0x009C41C8;

	/// <summary>The BML descriptor the model factory loads.</summary>
	public const uint ModelDescriptor = 0x009C41B8;

	/// <summary>Gets or sets the unit's loaded body model at <c>0x00A8E7E8</c> (native address, <c>0</c> when none).</summary>
	[OriginalGlobal(0x00A8E7E8)]
	public static uint Model { get; set; }

	/// <summary>
	/// The <c>0x0060A388</c> constructor: see <see cref="NpcBodyCommon.ConstructBody"/>, with <see cref="Vtable"/>,
	/// <see cref="TypeWordGlobal"/> and the model in <see cref="Model"/>.
	/// </summary>
	/// <param name="instance">The body object bytes.</param>
	/// <param name="baseArg">The first argument (passed to the base constructor <c>0x00609010</c>).</param>
	/// <param name="setupArg">The second argument (passed to <c>0x00786848</c>).</param>
	/// <param name="memory">Native memory holding the type word, the model and its parts record.</param>
	/// <param name="constructBase">The base constructor <c>0x00609010</c>.</param>
	/// <param name="setup">The setup routine <c>0x00786848</c>.</param>
	/// <param name="finish">The finishing routine <c>0x00606BC8</c>.</param>
	[Original(0x0060A388)]
	public static void Construct(byte[] instance, uint baseArg, uint setupArg, INativeMemory memory,
		Action<byte[], uint> constructBase, Action<byte[], uint> setup, Action<byte[]> finish) =>
		NpcBodyCommon.ConstructBody(instance, Vtable, TypeWordGlobal, () => Model, baseArg, setupArg, memory, constructBase, setup, finish);

	/// <summary>
	/// The <c>0x0060A488</c> model factory: allocates and loads the model from <see cref="ModelDescriptor"/>
	/// (<see cref="NpcBodyCommon.CreateModel"/>) and stores the result, or <c>0</c>, in <see cref="Model"/>.
	/// </summary>
	/// <param name="host">The allocator and loader.</param>
	/// <returns>The stored model (the original's <c>eax</c>).</returns>
	[Original(0x0060A488)]
	public static uint CreateModel(INpcBodyModelHost host)
	{
		uint model = NpcBodyCommon.CreateModel(ModelDescriptor, host);
		Model = model;
		return model;
	}

	/// <summary>
	/// The <c>0x0060A29C</c> model release: when <see cref="Model"/> is set, runs its deleting destructor
	/// (<c>0x004066A8</c>) with flag <c>1</c> and clears it.
	/// </summary>
	/// <param name="host">The model destructor.</param>
	[Original(0x0060A29C)]
	public static void ReleaseModel(INpcBodyModelHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		uint model = Model;
		if (model == 0)
		{
			return;
		}
		host.DestroyModel(model, 1);
		Model = 0;
	}

	/// <summary>
	/// The <c>0x0060A24C</c> destructor: restores <see cref="Vtable"/> and runs the <c>0x00B1EAA0</c> base destructor
	/// (<c>0x00608FC0</c>).
	/// </summary>
	/// <param name="instance">The body object bytes.</param>
	/// <param name="destroyBase">The base destructor <c>0x00608FC0</c>.</param>
	[Original(0x0060A24C)]
	public static void Destroy(byte[] instance, Action<byte[]> destroyBase)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(destroyBase);
		BinaryPrimitives.WriteUInt32LittleEndian(instance, Vtable);
		destroyBase(instance);
	}

	/// <summary>
	/// The <c>0x0060A228</c> deleting destructor: runs <see cref="Destroy"/> and frees the object (<c>0x005C2F74</c>) when
	/// bit 0 of <paramref name="flags"/> is set.
	/// </summary>
	/// <param name="instance">The body object bytes.</param>
	/// <param name="flags">The destructor flags.</param>
	/// <param name="destroyBase">The base destructor <c>0x00608FC0</c>.</param>
	/// <param name="free">The deallocator <c>0x005C2F74</c>.</param>
	[Original(0x0060A228)]
	public static void DeletingDestroy(byte[] instance, int flags, Action<byte[]> destroyBase, Action<byte[]> free) =>
		NpcBodyCommon.DeletingDestroy(instance, flags, o => Destroy(o, destroyBase), free);
}
