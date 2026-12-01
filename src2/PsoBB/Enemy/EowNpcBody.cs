using PsoBB.Core;

namespace PsoBB.Enemy;

/// <summary>
/// The <c>n_eow</c> NPC body (vtable <c>0x00B1F820</c>, derived from the <c>0x00B1EAA0</c> body base) and its unit's
/// shared body model (<c>bm_n_eow_i_body.bml</c>, descriptor <c>0x009C419C</c>) held at <c>0x00A8E7DC</c>.
/// </summary>
public static class EowNpcBody
{
	/// <summary>The vtable the constructor stores at +0.</summary>
	public const uint Vtable = 0x00B1F820;

	/// <summary>The global whose dword the constructor stores at +4.</summary>
	public const uint TypeWordGlobal = 0x009C41AC;

	/// <summary>The BML descriptor the model factory loads.</summary>
	public const uint ModelDescriptor = 0x009C419C;

	/// <summary>Gets or sets the unit's loaded body model at <c>0x00A8E7DC</c> (native address, <c>0</c> when none).</summary>
	public static uint Model { get => unchecked((uint)EowBodyObject.Model); set => EowBodyObject.Model = unchecked((int)value); }

	/// <summary>
	/// The <c>0x0060A0A4</c> constructor: see <see cref="NpcBodyCommon.ConstructBody"/>, with <see cref="Vtable"/>,
	/// <see cref="TypeWordGlobal"/> and the model in <see cref="Model"/>.
	/// </summary>
	/// <param name="instance">The body object bytes.</param>
	/// <param name="baseArg">The first argument (passed to the base constructor <c>0x00609010</c>).</param>
	/// <param name="setupArg">The second argument (passed to <c>0x00786848</c>).</param>
	/// <param name="memory">Native memory holding the type word, the model and its parts record.</param>
	/// <param name="constructBase">The base constructor <c>0x00609010</c>.</param>
	/// <param name="setup">The setup routine <c>0x00786848</c>.</param>
	/// <param name="finish">The finishing routine <c>0x00606BC8</c>.</param>
	[Original(0x0060A0A4)]
	public static void Construct(byte[] instance, uint baseArg, uint setupArg, INativeMemory memory,
		Action<byte[], uint> constructBase, Action<byte[], uint> setup, Action<byte[]> finish) =>
		NpcBodyCommon.ConstructBody(instance, Vtable, TypeWordGlobal, () => Model, baseArg, setupArg, memory, constructBase, setup, finish);

	/// <summary>
	/// The <c>0x0060A1A4</c> model factory: allocates and loads the model from <see cref="ModelDescriptor"/>
	/// (<see cref="NpcBodyCommon.CreateModel"/>) and stores the result, or <c>0</c>, in <see cref="Model"/>.
	/// </summary>
	/// <param name="host">The allocator and loader.</param>
	/// <returns>The stored model (the original's <c>eax</c>).</returns>
	[Original(0x0060A1A4)]
	public static uint CreateModel(INpcBodyModelHost host)
	{
		uint model = NpcBodyCommon.CreateModel(ModelDescriptor, host);
		Model = model;
		return model;
	}
}
