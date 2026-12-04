using PsoBB.Core;
using PsoBB.Enemy;

namespace PsoBB.Game;

/// <summary>
/// The unit model of the map object that draws <c>bm_o_boss4.bml</c> (descriptor <c>0x009C4944</c>), held at
/// <c>0x00A8EA78</c> (released by <c>0x00613BDC</c>).
/// </summary>
public static partial class Boss4MapObject
{
	/// <summary>The BML descriptor the model factory loads.</summary>
	public const uint ModelDescriptor = 0x009C4944;

	/// <summary>Gets or sets the unit's loaded model at <c>0x00A8EA78</c> (native address, <c>0</c> when none).</summary>
	[OriginalGlobal(0x00A8EA78)]
	public static uint Model { get; set; }

	/// <summary>
	/// The <c>0x00614CC8</c> model factory: allocates and loads the model from <see cref="ModelDescriptor"/>
	/// (<see cref="NpcBodyCommon.CreateModel"/>) and stores the result, or <c>0</c>, in <see cref="Model"/>.
	/// </summary>
	/// <param name="host">The allocator and loader.</param>
	/// <returns>The stored model (the original's <c>eax</c>).</returns>
	[Original(0x00614CC8)]
	public static uint CreateModel(INpcBodyModelHost host)
	{
		uint model = NpcBodyCommon.CreateModel(ModelDescriptor, host);
		Model = model;
		return model;
	}
}
